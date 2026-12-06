using System;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;

namespace RobotVisionScadaDemo
{
    public partial class MainWindow : Window
    {
        private readonly ModbusTcpService _modbus = new ModbusTcpService();
        private CancellationTokenSource? _pollCts;

        public MainWindow()
        {
            InitializeComponent();
            // 绑定日志和连接状态回调
            _modbus.OnLog += msg =>
            {
                Dispatcher.Invoke(() => AddLog(msg));
            };
            _modbus.OnConnectChanged += connected =>
            {
                Dispatcher.Invoke(() =>
                {
                    if (connected)
                    {
                        lblConnStatus.Content = "已连接";
                        lblConnStatus.Background = Brushes.LightGreen;
                        AddLog("✅ PLC 已连上");
                    }
                    else
                    {
                        lblConnStatus.Content = "未连接";
                        lblConnStatus.Background = Brushes.LightCoral;
                        AddLog("❌ PLC 断开");
                    }
                });
            };

        }

        private void AddLog(string msg)
        {
            var time = DateTime.Now.ToString("HH:mm:ss");
            txtLog.AppendText($"[{time}] {msg}\r\n");
            txtLog.ScrollToEnd();
        }

        private void BtnConnectPlc_Click(object sender, RoutedEventArgs e)
        {
            _modbus.StartMonitor("127.0.0.1", 502);
        }

        private async void BtnPollStart_Click(object sender, RoutedEventArgs e)
        {
            if (_pollCts != null) return;
            _pollCts = new CancellationTokenSource();
            var token = _pollCts.Token;
            AddLog("轮询启动");

            try
            {
                while (!token.IsCancellationRequested)
                {
                    if (_modbus.IsConnected)
                    {
                        var reg = _modbus.ReadHoldingRegisters(1, 0, 4);
                        AddLog($"轮询读到寄存器：{string.Join(",", reg)}");
                    }
                    await Task.Delay(500, token);
                }
            }
            catch (OperationCanceledException)
            {
                AddLog("轮询正常停止");
            }
            catch (Exception ex)
            {
                AddLog($"轮询异常：{ex.Message}");
            }
            finally
            {
                _pollCts.Dispose();
                _pollCts = null;
            }
        }

        private void BtnPollStop_Click(object sender, RoutedEventArgs e)
        {
            _pollCts?.Cancel();
        }

        private void BtnSaveRecipe_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var rec = new Recipe
                {
                    RecipeName = txtRecipeName.Text,
                    PosX = double.Parse(txtPosX.Text),
                    PosY = double.Parse(txtPosY.Text),
                    Speed = int.Parse(txtSpeed.Text)
                };
                RecipeHelper.SaveRecipe(rec, "recipe.json");
                AddLog("配方已保存到 recipe.json");
            }
            catch (Exception ex)
            {
                AddLog($"保存配方失败：{ex.Message}");
            }
        }

        private void BtnLoadRecipe_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var rec = RecipeHelper.LoadRecipe("recipe.json");
                txtRecipeName.Text = rec.RecipeName;
                txtPosX.Text = rec.PosX.ToString();
                txtPosY.Text = rec.PosY.ToString();
                txtSpeed.Text = rec.Speed.ToString();
                AddLog("配方加载完成");
            }
            catch (Exception ex)
            {
                AddLog($"加载配方失败：{ex.Message}");
            }
        }

        private void BtnWriteReg_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                _modbus.WriteSingleRegister(1, 0, 100);
                AddLog("写入寄存器成功：addr=0 val=100");
            }
            catch (Exception ex)
            {
                AddLog($"写寄存器失败：{ex.Message}");
            }
        }

        protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
        {
            _pollCts?.Cancel();
            _modbus.StopMonitor();
            base.OnClosing(e);
        }
    }
}
