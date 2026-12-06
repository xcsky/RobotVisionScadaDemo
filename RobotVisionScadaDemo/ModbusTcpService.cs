using System;
using System.Net.Sockets;
using System.Threading;
using Modbus.Device;

namespace RobotVisionScadaDemo
{
    public class ModbusTcpService
    {
        private TcpClient? _client;
        private ModbusIpMaster? _master;
        private string _ip = "127.0.0.1";
        private int _port = 502;

        private Thread? _monitorThread;
        private bool _monitorRunning;
        private readonly object _lockObj = new object();

        public event Action<string>? OnLog;
        public event Action<bool>? OnConnectChanged;

        public bool IsConnected
        {
            get
            {
                if (_client == null) return false;
                try
                {
                    return !_client.Client.Poll(0, SelectMode.SelectRead) && _client.Connected;
                }
                catch
                {
                    return false;
                }
            }
        }

        public void StartMonitor(string ip, int port = 502)
        {
            lock (_lockObj)
            {
                _ip = ip;
                _port = port;
                if (_monitorRunning) return;
                _monitorRunning = true;
            }

            _monitorThread = new Thread(MonitorLoop)
            {
                IsBackground = true
            };
            _monitorThread.Start();
            OnLog?.Invoke("Modbus 监测线程已启动");
        }

        public void StopMonitor()
        {
            lock (_lockObj)
            {
                _monitorRunning = false;
            }
            Close();
            OnLog?.Invoke("Modbus 监测线程停止");
        }

        private void MonitorLoop()
        {
            while (_monitorRunning)
            {
                if (!IsConnected)
                {
                    if (TryConnect())
                    {
                        OnLog?.Invoke($"Modbus 成功连接 {_ip}:{_port}");
                        OnConnectChanged?.Invoke(true);
                    }
                    else
                    {
                        OnLog?.Invoke($"Modbus 连接失败，等待重试 {_ip}:{_port}");
                        OnConnectChanged?.Invoke(false);
                    }
                }
                Thread.Sleep(1000);
            }
        }

        private bool TryConnect()
        {
            Close();
            try
            {
                _client = new TcpClient
                {
                    SendTimeout = 1000,
                    ReceiveTimeout = 1000
                };
                var ar = _client.BeginConnect(_ip, _port, null, null);
                var ok = ar.AsyncWaitHandle.WaitOne(1000);
                if (!ok)
                {
                    _client.Close();
                    _client = null;
                    return false;
                }
                _client.EndConnect(ar);
                _master = ModbusIpMaster.CreateIp(_client);
                return true;
            }
            catch
            {
                Close();
                return false;
            }
        }

        public ushort[] ReadHoldingRegisters(byte slaveId, ushort startAddr, ushort count)
        {
            if (!IsConnected || _master == null)
                throw new Exception("Modbus 当前未就绪");

            try
            {
                return _master.ReadHoldingRegisters(slaveId, startAddr, count);
            }
            catch
            {
                Close();
                throw;
            }
        }

        public void WriteSingleRegister(byte slaveId, ushort addr, ushort value)
        {
            if (!IsConnected || _master == null)
                throw new Exception("Modbus 当前未就绪");

            try
            {
                _master.WriteSingleRegister(slaveId, addr, value);
            }
            catch
            {
                Close();
                throw;
            }
        }

        public void Close()
        {
            _master?.Dispose();
            _client?.Close();
            _master = null;
            _client = null;
        }
    }
}
