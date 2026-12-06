using System.IO;
using Newtonsoft.Json;

namespace RobotVisionScadaDemo
{
    public static class RecipeHelper
    {
        public static void SaveRecipe(Recipe recipe, string path)
        {
            var json = JsonConvert.SerializeObject(recipe, Formatting.Indented);
            File.WriteAllText(path, json);
        }

        public static Recipe LoadRecipe(string path)
        {
            if (!File.Exists(path)) return new Recipe();
            var json = File.ReadAllText(path);
            return JsonConvert.DeserializeObject<Recipe>(json);
        }
    }
}
