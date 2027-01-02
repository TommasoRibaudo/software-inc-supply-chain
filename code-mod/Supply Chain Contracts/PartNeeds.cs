// How many of one of the player's computer parts are needed for the orders that were accepted
public class PartNeeds
{
    // Still to deliver, over all accepted orders
    public double Owed;
    public double Stock;
    // Made, but still in the factory
    public double Waiting;
    // Shops sell from the same stock
    public double Shops;
    // What has to be made on top, in whole boxes
    public double Make;
    // The first order there is not enough for, or null
    public PartOrder Short;
    public double ShortBy;
    // The factory will not make enough before that order's deadline
    public bool Late;
}
