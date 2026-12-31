// A batch of one of the player's computer parts, ordered by a company for one of its computers
public class PartOrder
{
    public const int Offered = 0;
    public const int Accepted = 1;
    public const int Finished = 2;

    public uint ID;
    public uint BuyerID;
    public uint PartID;
    public uint Amount;
    public uint Delivered;
    public float UnitPrice;
    public int State;
    // Offered: answer before this day. Accepted: everything has to be delivered by the deadline.
    // Finished: the day the last part was delivered.
    public SDateTime AnswerBy;
    public SDateTime Deadline;
}
