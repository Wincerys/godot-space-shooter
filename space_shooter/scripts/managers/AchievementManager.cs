using Godot;
using System.Collections.Generic;

// Autoload. Owns the achievement list, watches the rest of the game
// through signals it already emits, and persists unlocks to disk.
//
// Deliberately self-contained: it hooks in by listening for nodes
// entering the tree rather than requiring calls scattered through
// Player, LevelManager and the enemies. Nothing else needs to know it
// exists.
public partial class AchievementManager : Node
{
	private const string SavePath = "user://achievements.cfg";
	private const string Section = "unlocked";

	[Signal]
	public delegate void AchievementUnlockedEventHandler(string id, string name, string description);

	private readonly List<Achievement> _achievements = new()
	{
		new("first_blood",   "First Blood",     "Score your first points."),
		new("century",       "Getting Started", "Reach 100,000 points."),
		new("half_million",  "Sharpshooter",    "Reach 500,000 points."),
		new("millionaire",   "Ace Pilot",       "Reach 1,000,000 points."),
		new("fully_armed",   "Fully Armed",     "Reach weapon level 4."),
		new("escorted",      "Not Alone",       "Fly with two clone escorts at once."),
		new("cave_diver",    "Cave Diver",      "Reach the Gauntlet."),
		new("hive_mind",     "Into the Hive",   "Reach the Hive."),
		new("face_the_boss", "Face to Face",    "Reach a boss encounter."),
		new("boss_slayer",   "Boss Slayer",     "Defeat a boss.", true),
		new("full_cycle",    "Full Circle",     "Complete an entire cycle.", true),
		new("untouchable",   "Untouchable",     "Clear a stage without taking damage.", true),
		new("flawless",      "Flawless",        "Reach a boss without losing a life.", true)
	};

	private readonly Dictionary<string, Achievement> _byId = new();

	// Per-run and per-stage state.
	private bool _damagedThisStage;
	private bool _lostLifeThisRun;
	private int _lastKnownLives = -1;

	private Player _player;
	private LevelManager _levelManager;

	public IReadOnlyList<Achievement> Achievements => _achievements;
	public int UnlockedCount
	{
		get
		{
			int count = 0;
			foreach (Achievement achievement in _achievements)
				if (achievement.Unlocked)
					count++;
			return count;
		}
	}

	public override void _Ready()
	{
		foreach (Achievement achievement in _achievements)
			_byId[achievement.Id] = achievement;

		Load();

		// Autoload order isn't guaranteed, so wait a frame before
		// reaching for the other managers.
		CallDeferred(MethodName.ConnectToManagers);

		// Player and LevelManager are recreated on every scene change,
		// so hook them as they enter the tree rather than once at start.
		GetTree().NodeAdded += OnNodeAdded;
	}

	public override void _ExitTree()
	{
		if (GetTree() != null)
			GetTree().NodeAdded -= OnNodeAdded;
	}

	private void ConnectToManagers()
	{
		if (GetNodeOrNull<ScoreManager>("/root/ScoreManager") is ScoreManager score)
			score.ScoreChanged += OnScoreChanged;
	}

	private void OnNodeAdded(Node node)
	{
		switch (node)
		{
			case Player player:
				_player = player;
				_lostLifeThisRun = false;
				_lastKnownLives = -1;
				player.LivesChanged += OnLivesChanged;
				player.DamageTaken += OnDamageTaken;
				break;

			case PlayerWeapons weapons:
				weapons.WeaponLevelChanged += OnWeaponLevelChanged;
				break;

			case LevelManager manager:
				_levelManager = manager;
				manager.LevelStarted += OnLevelStarted;
				manager.LevelCleared += OnLevelCleared;
				break;

			case CloneDrone:
				CheckEscorts();
				break;
		}
	}

	// --- Condition checks --------------------------------------------

	private void OnScoreChanged(int score)
	{
		if (score > 0)
			Unlock("first_blood");

		if (score >= 100_000)
			Unlock("century");

		if (score >= 500_000)
			Unlock("half_million");

		if (score >= 1_000_000)
			Unlock("millionaire");
	}

	private void OnWeaponLevelChanged(int level)
	{
		if (level >= 4)
			Unlock("fully_armed");
	}

	// Counted from the tree rather than tracked, so it stays correct if
	// an escort is lost and replaced.
	private void CheckEscorts()
	{
		int clones = 0;

		foreach (Node node in GetTree().CurrentScene?.GetChildren() ?? new Godot.Collections.Array<Node>())
		{
			if (node is CloneDrone && !node.IsQueuedForDeletion())
				clones++;
		}

		if (clones >= 2)
			Unlock("escorted");
	}

	private void OnDamageTaken(Vector2 hitPosition, bool lethal)
	{
		_damagedThisStage = true;
	}

	private void OnLivesChanged(int lives)
	{
		// First report is the starting value, not a loss.
		if (_lastKnownLives >= 0 && lives < _lastKnownLives)
			_lostLifeThisRun = true;

		_lastKnownLives = lives;
	}

	private void OnLevelStarted(int level, int cycle, string levelName)
	{
		_damagedThisStage = false;

		switch (levelName)
		{
			case "Gauntlet":
				Unlock("cave_diver");
				break;

			case "Hive":
				Unlock("hive_mind");
				break;

			case "Boss":
				Unlock("face_the_boss");

				if (!_lostLifeThisRun)
					Unlock("flawless");
				break;
		}
	}

	private void OnLevelCleared(int level, int cycle)
	{
		if (!_damagedThisStage)
			Unlock("untouchable");

		if (_levelManager != null && IsInstanceValid(_levelManager) &&
			level == _levelManager.LevelsPerCycle)
		{
			Unlock("boss_slayer");
			Unlock("full_cycle");
		}
	}

	// --- Unlocking and persistence -----------------------------------

	public void Unlock(string id)
	{
		if (!_byId.TryGetValue(id, out Achievement achievement))
		{
			GD.PushWarning($"AchievementManager: unknown achievement '{id}'.");
			return;
		}

		if (achievement.Unlocked)
			return;

		achievement.Unlocked = true;
		Save();

		EmitSignal(SignalName.AchievementUnlocked,
			achievement.Id, achievement.Name, achievement.Description);

		GD.Print($"Achievement unlocked: {achievement.Name}");
	}

	public bool IsUnlocked(string id) =>
		_byId.TryGetValue(id, out Achievement achievement) && achievement.Unlocked;

	public void ResetAll()
	{
		foreach (Achievement achievement in _achievements)
			achievement.Unlocked = false;

		Save();
	}

	private void Save()
	{
		var config = new ConfigFile();

		foreach (Achievement achievement in _achievements)
			config.SetValue(Section, achievement.Id, achievement.Unlocked);

		if (config.Save(SavePath) != Error.Ok)
			GD.PushWarning("AchievementManager: failed to save achievements.");
	}

	private void Load()
	{
		var config = new ConfigFile();

		if (config.Load(SavePath) != Error.Ok)
			return;

		foreach (Achievement achievement in _achievements)
			achievement.Unlocked = (bool)config.GetValue(Section, achievement.Id, false);
	}
}