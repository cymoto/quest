namespace Quest.Combat.Units;

/// <summary>Anything that stands on the grid and has HP.</summary>
public abstract class CombatUnit
{
    protected CombatUnit(int id, GridPos pos, int facing, double hp, double maxHp)
    {
        Id = id;
        Pos = pos;
        Facing = facing;
        Hp = hp;
        MaxHp = maxHp;
    }

    public int Id { get; }
    public GridPos Pos { get; set; }
    public int Facing { get; set; }
    public double Hp { get; set; }
    public double MaxHp { get; set; }

    public GridPos Ahead(int squares = 1) => Pos.Ahead(Facing, squares);
}
