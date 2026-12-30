using Godot;
using System.Collections.Generic;

// Autoload. Two jobs:
//
//  1. A persistent index -- which power-ups the player has ever picked
//     up. Undiscovered entries stay masked on the index screen.
//  2. Per-run stack counts, so the HUD can show what is currently
//     active without Player or PlayerWeapons having to expose their
//     internals.
//
// Counting pickups here rather than reading the player's state keeps
// this out of the gameplay classes entirely -- PowerUp reports a
// collection and everything else follows from that.
public partial class PowerUpCodex : Node
{
	private const string SavePath = "user://powerups.cfg";
	private const string Section = "discovered";

	[Signal]
	public delegate void PowerUpCollectedEventHandler(int type);

	[Signal]
	public delegate void RunResetEventHandler();

	public sealed class Entry
	{
		public PowerUpType Type { get; }
		public string Name { get; }
		public string Description { get; }
		public string ShortLabel { get; }

		// Sprite sheet and its grid, matching PowerUp.ConfigureSprite.
		public string TexturePath { get; }
		public int Columns { get; }
		public int Rows { get; }

		// Frames to cycle. Clone and Wingtip sheets end with destruction
		// frames that should not appear on a pickup icon.
		public int AnimationFrames { get; }

		// Permanent upgrades stack over a run; one-shots and timed
		// effects do not, and are shown without a count.
		public bool Stacks { get; }

		public Entry(PowerUpType type, string name, string shortLabel, string description,
			bool stacks, string texturePath, int columns, int rows, int animationFrames)
		{
			Type = type;
			Name = name;
			ShortLabel = shortLabel;
			Description = description;
			Stacks = stacks;
			TexturePath = texturePath;
			Columns = columns;
			Rows = rows;
			AnimationFrames = animationFrames;
		}
	}

	private static readonly Entry[] Entries =
	{
		new(PowerUpType.Weapon, "Weapon Up", "WPN",
			"Raises weapon level by one, up to four. Each level adds another shot and widens the spread.",
			true, "res://assets/24bit/PUWeapon.png", 4, 2, 8),
		new(PowerUpType.Laser, "Laser", "LSR",
			"Permanently cuts your fire cooldown by 12%, down to a floor of 45% of the base rate.",
			true, "res://assets/24bit/PULaser.png", 4, 2, 8),
		new(PowerUpType.Missile, "Missiles", "MSL",
			"Fires a missile every third shot. At weapon level 3 or above the missiles seek targets.",
			false, "res://assets/24bit/PUMissil.png", 4, 2, 8),
		new(PowerUpType.Speed, "Speed Up", "SPD",
			"Permanently increases movement speed by 8%, up to a maximum of 40% faster.",
			true, "res://assets/24bit/PUSpeed.png", 4, 2, 8),
		new(PowerUpType.Clone, "Clone", "CLN",
			"Adds an escort drone that trails behind you and fires alongside. Maximum of two.",
			true, "res://assets/24bit/clone.png", 4, 5, 16),
		new(PowerUpType.Wingtip, "Wingtips", "WNG",
			"Bolts a side pod to the ship firing angled outward, widening your cone. Maximum of two.",
			true, "res://assets/24bit/Wingtip.png", 4, 3, 8),
		new(PowerUpType.Shield, "Shield", "SHD",
			"Restores 30 energy immediately, capped at your maximum.",
			false, "res://assets/24bit/PUShield.png", 4, 2, 8),
		new(PowerUpType.Score, "Score Bonus", "SCR",
			"Awards 5,000 points instantly.",
			false, "res://assets/24bit/PUScore.png", 4, 2, 8),
		new(PowerUpType.Life, "Extra Life", "LIF",
			"Grants an additional life. Only ever dropped by enemies, and rarely.",
			false, "res://assets/24bit/PULife.png", 1, 1, 1),
		new(PowerUpType.Invulnerability, "Invulnerability", "INV",
			"Five seconds of immunity to all damage.",
			false, "res://assets/24bit/PUInvuln.png", 4, 2, 8),
		new(PowerUpType.Dive, "Dive", "DIV",
			"An instant dash in your direction of travel, with two seconds of immunity.",
			false, "res://assets/24bit/PUDive.png", 4, 2, 8)
	};

	private readonly HashSet<PowerUpType> _discovered = new();
	private readonly Dictionary<PowerUpType, int> _runCounts = new();

	public static IReadOnlyList<Entry> AllEntries => Entries;

	public int DiscoveredCount => _discovered.Count;
	public int TotalCount => Entries.Length;

	public override void _Ready()
	{
		Load();

		// A new Player entering the tree means a new run, so the
		// per-run tallies start clean.
		GetTree().NodeAdded += OnNodeAdded;
	}

	public override void _ExitTree()
	{
		if (GetTree() != null)
			GetTree().NodeAdded -= OnNodeAdded;
	}

	private void OnNodeAdded(Node node)
	{
		if (node is Player)
			ResetRun();
	}

	public static Entry GetEntry(PowerUpType type)
	{
		foreach (Entry entry in Entries)
			if (entry.Type == type)
				return entry;

		return null;
	}

	// Called by PowerUp when the player picks one up.
	public void Report(PowerUpType type)
	{
		if (_discovered.Add(type))
			Save();

		_runCounts.TryGetValue(type, out int current);
		_runCounts[type] = current + 1;

		EmitSignal(SignalName.PowerUpCollected, (int)type);
	}

	public bool IsDiscovered(PowerUpType type) => _discovered.Contains(type);

	public int RunCount(PowerUpType type) =>
		_runCounts.TryGetValue(type, out int count) ? count : 0;

	public void ResetRun()
	{
		_runCounts.Clear();
		EmitSignal(SignalName.RunReset);
	}

	public void ResetDiscovered()
	{
		_discovered.Clear();
		Save();
	}

	private void Save()
	{
		var config = new ConfigFile();

		foreach (Entry entry in Entries)
			config.SetValue(Section, entry.Type.ToString(), _discovered.Contains(entry.Type));

		if (config.Save(SavePath) != Error.Ok)
			GD.PushWarning("PowerUpCodex: failed to save discovery state.");
	}

	private void Load()
	{
		var config = new ConfigFile();

		if (config.Load(SavePath) != Error.Ok)
			return;

		foreach (Entry entry in Entries)
		{
			if ((bool)config.GetValue(Section, entry.Type.ToString(), false))
				_discovered.Add(entry.Type);
		}
	}
}