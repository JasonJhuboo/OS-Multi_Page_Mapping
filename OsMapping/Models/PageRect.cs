namespace OsMapping.Models;

public sealed record PageRect(double Left, double Bottom, double Right, double Top)
{
    public double Width => Right - Left;

    public double Height => Top - Bottom;

    public double CentreX => (Left + Right) / 2;

    public double CentreY => (Bottom + Top) / 2;

    public PageRect Inset(double points)
    {
        return new PageRect(Left + points, Bottom + points, Right - points, Top - points);
    }
}
