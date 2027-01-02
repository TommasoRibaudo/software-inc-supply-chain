using System.Globalization;

// Numbers read from the saved game. A text that is not a number becomes 0 and is counted, and never an error:
// the game switches a mod off as soon as one of its methods fails, also when the mod itself would have dealt with it.
public static class Num
{
    // How many texts were not numbers since this was last set to 0
    public static int Bad = 0;

    public static uint U(string text)
    {
        uint value;
        if (uint.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out value)) { return value; }
        Bad++;
        return 0u;
    }

    public static int I(string text)
    {
        int value;
        if (int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out value)) { return value; }
        Bad++;
        return 0;
    }

    public static double D(string text)
    {
        double value;
        if (double.TryParse(text, NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out value)) { return value; }
        Bad++;
        return 0.0;
    }

    public static float F(string text)
    {
        float value;
        if (float.TryParse(text, NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out value)) { return value; }
        Bad++;
        return 0f;
    }
}
