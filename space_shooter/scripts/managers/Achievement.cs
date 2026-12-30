using Godot;

// One achievement definition plus its unlocked state. Definitions live in
// AchievementManager; this is just the record.
public sealed class Achievement
{
	public string Id { get; }
	public string Name { get; }
	public string Description { get; }

	// Hidden achievements show as "???" until unlocked, so they don't
	// spoil later stages on the list screen.
	public bool Hidden { get; }

	public bool Unlocked { get; set; }

	public Achievement(string id, string name, string description, bool hidden = false)
	{
		Id = id;
		Name = name;
		Description = description;
		Hidden = hidden;
	}
}