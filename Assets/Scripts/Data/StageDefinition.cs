using System.Collections.Generic;

namespace VibeFighter
{
    public class StageSpec
    {
        public string id;
        public string label;
        public string subtitle;
        public bool hasAnimatedProps;
    }

    public static class StageCatalog
    {
        private static readonly List<StageSpec> s_stages = new List<StageSpec>
        {
            new StageSpec
            {
                id = "rooftop-twilight",
                label = "Rooftop Twilight",
                subtitle = "Neon dusk skyline with spinning turbines",
                hasAnimatedProps = true
            },
            new StageSpec
            {
                id = "rooftop-sunset",
                label = "Rooftop Sunset",
                subtitle = "Golden hour over the downtown arena",
                hasAnimatedProps = false
            }
        };

        public static IReadOnlyList<StageSpec> All => s_stages;

        public static StageSpec Get(string id)
        {
            for (int i = 0; i < s_stages.Count; i++)
            {
                if (s_stages[i].id == id) return s_stages[i];
            }
            return s_stages[0];
        }
    }
}
