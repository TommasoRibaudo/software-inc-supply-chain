// A free tool that volunteers make
public class OpenProject
{
    public string Type;
    public string Category;
    public string Name;
    public int Version;
    // The newest version, 0 while they work on the first one
    public uint ProductID;
    // Towards the next version, from 0 to 1
    public double Progress;
    // How good they are, compared with the best paid tool: 1 is just as good
    public double Level;
    // Months in a row that nobody built anything with it
    public int Unused;
    // Times in a row that a finished version could not be released
    public int Failed;
    // What the player pays them, by month and so far
    public double Monthly;
    public double Paid;
}
