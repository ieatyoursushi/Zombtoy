using UnityEngine.UI;

public static class HealthBar
{
    public static void Configure(Slider bar, int maximum, int current)
    {
        if (!bar) return;
        // Slider drives the anchors. Any extra horizontal pixels remain even at zero HP.
        var fill = bar.fillRect;
        if (fill)
        {
            var min = fill.offsetMin;
            var max = fill.offsetMax;
            min.x = max.x = 0;
            fill.offsetMin = min;
            fill.offsetMax = max;
        }
        bar.minValue = 0;
        bar.maxValue = maximum;
        bar.SetValueWithoutNotify(current);
    }
}
