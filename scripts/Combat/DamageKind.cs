namespace Quest.Combat;

/// <summary>
/// What kind of damage a hit does. Holy damage (the Paladin's holy lance and holy wave, the Cleric's holy arrow)
/// goes through armor and hits a faded wraith; everything else is normal.
/// </summary>
public enum DamageKind { Normal, Holy }
