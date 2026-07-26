namespace SparkForge.Core.Contracts;

public sealed class TransformationGraphNode
{
    public string Id { get; set; }

    public CharacterRecord Character { get; set; }

    public double X { get; set; }

    public double Y { get; set; }

    public TransformationGraphNode(string id, CharacterRecord character, double x, double y)
    {
        Id = id;
        Character = character;
        X = x;
        Y = y;
    }
}
