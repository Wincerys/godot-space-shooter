using Godot;
using System;
using System.Collections.Generic;

// Level flow, driven by a table rather than per-level branching.
//
// Each level is one LevelDefinition: how it ends (wave count or a
// duration), and a set of spawn tracks that each fire on their own
// interval. Adding a level is a new entry in BuildLevels() -- no changes
// to the phase logic below it.
public partial class LevelManager : Node2D
{
	public const string ThreatGroup = "level_threats";

	public enum LevelPhase { Preparing, Spawning, Clearing, Break, Stopped }

	// Space: drifting rock formations, open playfield.
	// Cave:  contoured walls down both sides with collision, required by
	//        the wall-mounted enemies, which need a surface to mount on.
	public enum SceneryMode { Space, Cave }

	[Export(PropertyHint.Range, "0,10,0.5,or_greater")] public float InitialDelay { get; set; } = 2f;
	[Export(PropertyHint.Range, "0,10,0.5,or_greater")] public float TransitionDelay { get; set; } = 0.5f;

	// Scales every level's length at once -- 1.0 is the tuned baseline,
	// 2.0 makes every level twice as long. Multiplies both timed levels
	// (Duration) and wave-count levels (WaveTarget), so the whole cycle
	// stretches evenly without editing the table.
	[Export(PropertyHint.Range, "0.25,5,0.25,or_greater")] public float LevelLengthScale { get; set; } = 1.5f;

	[Export] public float HealthPerBoss { get; set; } = 0.21f;
	[Export] public float HealthPerStage { get; set; } = 0.09f;
	[Export] public float EnemyFrequencyPerBoss { get; set; } = 0.10f;
	[Export] public float EnemyFrequencyPerStage { get; set; } = 0.02f;
	[Export] public float AsteroidFrequencyPerBoss { get; set; } = 0.18f;
	[Export] public float AsteroidFrequencyPerStage { get; set; } = 0.05f;
	[Export] public float MaxMetalFrequency { get; set; } = 2f;

	[Signal] public delegate void LevelStartedEventHandler(int level, int cycle, string levelName);
	[Signal] public delegate void LevelClearedEventHandler(int level, int cycle);
	[Signal] public delegate void PhaseChangedEventHandler(int phase);

	// Set this starting stage temporarily to jump ahead with matching difficulty.
	public int CurrentStage { get; private set; } = 1;
	public int CurrentCycle => (CurrentStage - 1) / LevelsPerCycle + 1;
	// Encounter within the cycle, retained for stage definitions, music and signals.
	public int CurrentLevel => (CurrentStage - 1) % LevelsPerCycle + 1;
	public LevelPhase Phase { get; private set; } = LevelPhase.Stopped;

	public int LevelsPerCycle => _levels.Count;
	public string CurrentLevelName => CurrentDefinition.Name;

	private LevelDefinition CurrentDefinition =>
		_levels[CurrentLevel - 1];

	// --- Level table -------------------------------------------------

	private enum SpawnKind { Enemy, MixedAsteroid, MetalAsteroid }

	private sealed class SpawnTrack
	{
		public SpawnKind Kind;
		public float Interval;
		public float FirstDelay;
		public Action Spawn;

		// Runtime
		public float Timer;
	}

	private sealed class LevelDefinition
	{
		public string Name;

		// Ends after this many alternating formations. 0 = use Duration.
		public int WaveTarget;

		// Ends after this many seconds. Ignored when WaveTarget is set.
		public float Duration;

		// Boss levels skip spawn tracks and go straight to Clearing.
		public bool IsBoss;

		public SceneryMode Scenery = SceneryMode.Space;

		public List<SpawnTrack> Tracks = new();
	}

	private List<LevelDefinition> _levels;

	private readonly RandomNumberGenerator _random = new();

	private DroneSpawner _droneSpawner;
	private RusherSpawner _rusherSpawner;
	private AsteroidSpawner _asteroidSpawner;
	private Player _player;

	private float _phaseRemaining;
	private float _clearCheckTimer;
	private int _wavesSpawned;
	private int _gunsSpawned;

	public override void _Ready()
	{
		_random.Randomize();

		_droneSpawner = new DroneSpawner(this, _random);
		_rusherSpawner = new RusherSpawner(this, _random);
		_asteroidSpawner = new AsteroidSpawner(this, _random);

		_levels = BuildLevels();
		CurrentStage = Mathf.Max(1, CurrentStage);

		AddToGroup("level_manager");
		_player = GetTree().GetFirstNodeInGroup("player") as Player;

		if (_player != null)
			_player.PlayerDied += OnPlayerDied;

		_phaseRemaining = Mathf.Max(0f, InitialDelay);
		SetPhase(LevelPhase.Preparing);
	}

	public override void _ExitTree()
	{
		if (IsInstanceValid(_player))
			_player.PlayerDied -= OnPlayerDied;
	}

	private List<LevelDefinition> BuildLevels() => new()
	{
		// 1 -- Formations: alternating drone and rusher waves, the
		// occasional asteroid to keep the screen from going empty.
		new LevelDefinition
		{
			Name = "Formations",
			WaveTarget = 6,
			Tracks =
			{
				new SpawnTrack { Interval = 3.75f, Spawn = SpawnAlternatingFormation },
				new SpawnTrack { Kind = SpawnKind.MixedAsteroid, Interval = 5f, FirstDelay = 3f, Spawn = SpawnMixedAsteroid }
			}
		},

		// 2 -- Asteroid Belt: dense rocks, light drone pressure.
		new LevelDefinition
		{
			Name = "Asteroid Belt",
			Duration = 25f,
			Tracks =
			{
				new SpawnTrack { Kind = SpawnKind.MixedAsteroid, Interval = 0.75f, Spawn = SpawnMixedAsteroid },
				new SpawnTrack { Interval = 10f, FirstDelay = 10f, Spawn = () => _droneSpawner.SpawnSmallWave() },
				new SpawnTrack { Kind = SpawnKind.MetalAsteroid, Interval = 6f, FirstDelay = 4f, Spawn = SpawnMetalAsteroid }
			}
		},

		// 3 -- Swarm: lots of fragile spinners, high volume, low threat.
		new LevelDefinition
		{
			Name = "Swarm",
			Duration = 26f,
			Tracks =
			{
				new SpawnTrack { Interval = 1.6f, Spawn = SpawnSpinnerCluster },
				new SpawnTrack { Interval = 6f, FirstDelay = 3f, Spawn = () => _droneSpawner.SpawnSmallWave() },
				new SpawnTrack { Kind = SpawnKind.MixedAsteroid, Interval = 5f, FirstDelay = 2f, Spawn = SpawnMixedAsteroid }
			}
		},

		// 4 -- Mixed Combat: the original blend, now the midpoint.
		new LevelDefinition
		{
			Name = "Mixed Combat",
			Duration = 30f,
			Tracks =
			{
				new SpawnTrack { Interval = 4f, Spawn = SpawnAlternatingFormation },
				new SpawnTrack { Kind = SpawnKind.MixedAsteroid, Interval = 1.25f, Spawn = SpawnMixedAsteroid },
				new SpawnTrack { Interval = 9f, FirstDelay = 6f, Spawn = SpawnHomer }
			}
		},

		// 5 -- Gauntlet: static threats that punish bad positioning
		// rather than slow reactions.
		new LevelDefinition
		{
			Name = "Gauntlet",
			Duration = 32f,
			Scenery = SceneryMode.Cave,
			Tracks =
			{
				new SpawnTrack { Interval = 7f, Spawn = SpawnWallHugger },
				new SpawnTrack { Interval = 5.5f, FirstDelay = 2f, Spawn = SpawnOrganicGun },
				new SpawnTrack { Kind = SpawnKind.MixedAsteroid, Interval = 2f, Spawn = SpawnMixedAsteroid }
			}
		},

		// 6 -- Hive: heavy armour and splitting pods, the pre-boss wall.
		new LevelDefinition
		{
			Name = "Hive",
			Duration = 34f,
			Tracks =
			{
				new SpawnTrack { Interval = 11f, Spawn = SpawnPod },
				new SpawnTrack { Interval = 6f, FirstDelay = 3f, Spawn = SpawnLoner },
				new SpawnTrack { Interval = 7f, FirstDelay = 5f, Spawn = SpawnHomer },
				new SpawnTrack { Kind = SpawnKind.MixedAsteroid, Interval = 5f, FirstDelay = 2f, Spawn = SpawnMixedAsteroid }
			}
		},

		// 7 -- Boss.
		new LevelDefinition { Name = "Boss", IsBoss = true }
	};

	// --- Phase loop --------------------------------------------------

	public override void _Process(double delta)
	{
		float dt = (float)delta;

		switch (Phase)
		{
			case LevelPhase.Preparing:
			case LevelPhase.Break:
				_phaseRemaining -= dt;

				if (_phaseRemaining <= 0f)
				{
					if (Phase == LevelPhase.Break)
						AdvanceLevel();

					StartLevel();
				}
				break;

			case LevelPhase.Spawning:
				UpdateSpawning(dt);
				break;

			case LevelPhase.Clearing:
				_clearCheckTimer -= dt;

				if (_clearCheckTimer <= 0f)
				{
					_clearCheckTimer = 0.1f;

					// Include queued deaths until their fragments have
					// entered the tree.
					if (!HasBlockingThreats())
					{
						_phaseRemaining = Mathf.Max(0f, TransitionDelay);
						SetPhase(LevelPhase.Break);
						EmitSignal(SignalName.LevelCleared, CurrentLevel, CurrentCycle);
						GD.Print($"Stage {CurrentStage} cleared (cycle {CurrentCycle}).");
					}
				}
				break;
		}
	}

	private bool HasBlockingThreats()
	{
		foreach (Node threat in GetTree().GetNodesInGroup(ThreatGroup))
		{
			// Wall enemies and their shots carry over; keep them in the group for missile targeting.
			if (threat is WallHugger || threat is OrganicGun ||
				threat is EnemyBullet { BlocksStageClear: false })
				continue;
			return true;
		}
		return false;
	}

	private void StartLevel()
	{
		LevelDefinition level = CurrentDefinition;

		_wavesSpawned = 0;
		_clearCheckTimer = 0f;
		_phaseRemaining = level.Duration > 0f
			? level.Duration * Mathf.Max(0.1f, LevelLengthScale)
			: float.MaxValue;

		// Reset every track to its opening delay so a level always
		// begins the same way regardless of how the last one ended.
		foreach (SpawnTrack track in level.Tracks)
			track.Timer = track.FirstDelay;

		ApplyScenery(level.Scenery);

		SetPhase(LevelPhase.Spawning);
		EmitSignal(SignalName.LevelStarted, CurrentLevel, CurrentCycle, level.Name);
		GD.Print($"Stage {CurrentStage}: {level.Name} (cycle {CurrentCycle})" +
			$" | HP x{HealthScale:F2}" +
			$" | Spawn frequency: enemies x{SpawnFrequency(SpawnKind.Enemy):F2}," +
			$" breakable asteroids x{AsteroidFrequency:F2}, metal asteroids x{MetalFrequency:F2}" +
			(MetalFrequency < AsteroidFrequency ? " (capped)" : "") +
			$" | Stage length x{LevelLengthScale:F2}" +
			(level.WaveTarget > 0 ? $" | Formations: {ScaledWaveTarget(level)}" : "") +
			(level.IsBoss ? " | Boss stage: no spawn tracks" : ""));

		if (level.IsBoss)
		{
			Boss boss = ResourceLoader
				.Load<PackedScene>("res://scenes/enemy/boss.tscn")
				.Instantiate<Boss>();

			GetTree().CurrentScene.AddChild(boss);

			// The boss stays until killed; the clearing check waits for
			// it and its shots.
			SetPhase(LevelPhase.Clearing);
		}
	}

	private void UpdateSpawning(float delta)
	{
		LevelDefinition level = CurrentDefinition;

		// Duration-based levels end on the clock.
		if (level.WaveTarget <= 0)
		{
			_phaseRemaining -= delta;

			if (_phaseRemaining <= 0f)
			{
				SetPhase(LevelPhase.Clearing);
				return;
			}
		}

		foreach (SpawnTrack track in level.Tracks)
		{
			track.Timer -= delta;

			if (track.Timer > 0f)
				continue;

			track.Spawn?.Invoke();
			track.Timer = Mathf.Max(0.1f, track.Interval / SpawnFrequency(track.Kind));
		}

		// Wave-count levels end once enough has been sent out.
		if (level.WaveTarget > 0 && _wavesSpawned >= ScaledWaveTarget(level))
			SetPhase(LevelPhase.Clearing);
	}

	private int ScaledWaveTarget(LevelDefinition level) =>
		Mathf.Max(1, 1 + Mathf.RoundToInt(
			(Mathf.Max(1, Mathf.RoundToInt(level.WaveTarget * Mathf.Max(0.1f, LevelLengthScale))) - 1)
			* SpawnFrequency(SpawnKind.Enemy)));

	// The first cycle is untouched. A boss bonus replaces the stage bonus
	// at each cycle boundary; all bonuses are based on the original values.
	private float AdditiveScale(float perBoss, float perStage)
	{
		if (CurrentCycle <= 1)
			return 1f;
		int bosses = CurrentCycle - 1;
		int stages = (CurrentCycle - 2) * (LevelsPerCycle - 1) + CurrentLevel - 1;
		return 1f + bosses * Mathf.Max(0f, perBoss) + stages * Mathf.Max(0f, perStage);
	}

	public float HealthScale => AdditiveScale(HealthPerBoss, HealthPerStage);
	private float AsteroidFrequency => AdditiveScale(AsteroidFrequencyPerBoss, AsteroidFrequencyPerStage);
	private float MetalFrequency => Mathf.Min(AsteroidFrequency, Mathf.Max(1f, MaxMetalFrequency));

	private float SpawnFrequency(SpawnKind kind) => kind switch
	{
		SpawnKind.MixedAsteroid => 0.67f * AsteroidFrequency + 0.33f * MetalFrequency,
		SpawnKind.MetalAsteroid => MetalFrequency,
		_ => AdditiveScale(EnemyFrequencyPerBoss, EnemyFrequencyPerStage)
	};

	private void SpawnMixedAsteroid() =>
		_asteroidSpawner.Spawn(0.33f * MetalFrequency / SpawnFrequency(SpawnKind.MixedAsteroid));

	// Switches the backdrop between open space and cave walls.
	//
	// Cave walls fill the screen immediately when switched on: they
	// scroll at 35 px/s, so letting them arrive naturally would eat
	// ~20s of a 32s stage, and the wall enemies would have nothing to
	// mount on until then. The level transition card is fading over the
	// top at that moment, which hides the pop-in.
	//
	// Leaving the cave is left to the natural scroll, so the walls run
	// out gradually and it reads as flying back out into open space.
	private void ApplyScenery(SceneryMode mode)
	{
		bool cave = mode == SceneryMode.Cave;

		foreach (Node node in GetTree().GetNodesInGroup("foreground_scenery"))
		{
			if (node is ForegroundScenery walls)
				walls.SetGenerating(cave, true);
		}

		foreach (Node node in GetTree().GetNodesInGroup("scenery_generator"))
		{
			if (node is SceneryGenerator rocks)
				rocks.SetGenerating(!cave);
		}
	}

	private void AdvanceLevel()
	{
		CurrentStage++;
	}

	private void SetPhase(LevelPhase phase)
	{
		Phase = phase;
		EmitSignal(SignalName.PhaseChanged, (int)phase);
	}

	private void OnPlayerDied()
	{
		SetPhase(LevelPhase.Stopped);
		SetProcess(false);
	}

	// --- Spawn helpers -----------------------------------------------

	private const float SpawnTop = -60f;
	private const float SpawnMinX = 300f;
	private const float SpawnMaxX = 660f;

	private void SpawnAlternatingFormation()
	{
		if (_wavesSpawned % 2 == 0)
			_droneSpawner.Spawn(_random.RandiRange(0, 3));
		else
			_rusherSpawner.Spawn(_random.RandiRange(0, 3));
		_wavesSpawned++;
	}

	private Node2D SpawnScene(string path)
	{
		var packed = ResourceLoader.Load<PackedScene>(path);

		if (packed == null)
		{
			GD.PushWarning($"LevelManager: missing scene at {path}.");
			return null;
		}

		var node = packed.Instantiate<Node2D>();

		// Position BEFORE AddChild: _Ready fires on AddChild, and
		// several enemies cache their start position there.
		node.Position = new Vector2(
			_random.RandfRange(SpawnMinX, SpawnMaxX), SpawnTop);

		GetTree().CurrentScene.AddChild(node);
		return node;
	}

	private void SpawnSpinnerCluster()
	{
		// Spinners are weak individually, so they arrive in threes with
		// staggered weave phases to spread them across the screen.
		int count = _random.RandiRange(3, 5);
		float halfWidth = (count - 1) * 45f * 0.5f;
		float baseX = _random.RandfRange(SpawnMinX + halfWidth, SpawnMaxX - halfWidth);

		for (int i = 0; i < count; i++)
		{
			var packed = ResourceLoader.Load<PackedScene>("res://scenes/enemy/spinner.tscn");

			if (packed == null)
			{
				GD.PushWarning("LevelManager: missing res://scenes/enemy/spinner.tscn.");
				return;
			}

			Spinner spinner = packed.Instantiate<Spinner>();
			spinner.Setup(i * 0.7f);

			// Position first -- Spinner caches _startX in _Ready, so
			// adding it to the tree beforehand would pin the whole
			// cluster's weave to x = 0.
			spinner.Position = new Vector2(
				baseX + i * 45f - halfWidth,
				SpawnTop - i * 30f);

			GetTree().CurrentScene.AddChild(spinner);
		}
	}

	private void SpawnWallHugger()
	{
		var packed = ResourceLoader.Load<PackedScene>("res://scenes/enemy/wallhugger.tscn");

		if (packed == null)
		{
			GD.PushWarning("LevelManager: missing res://scenes/enemy/wallhugger.tscn.");
			return;
		}

		bool left = _random.Randf() < 0.5f;
		ForegroundObstacle wall = WallPatrol.FindWall(this, left) ?? WallPatrol.FindWall(this, !left);
		if (wall != null)
			packed.Instantiate<WallHugger>().MountTo(wall);
	}

	private void SpawnOrganicGun()
	{
		var packed = ResourceLoader.Load<PackedScene>("res://scenes/enemy/organicgun.tscn");

		if (packed == null)
		{
			GD.PushWarning("LevelManager: missing res://scenes/enemy/organicgun.tscn.");
			return;
		}

		bool left = _gunsSpawned % 2 == 0;
		ForegroundObstacle wall = WallPatrol.FindWall(this, left) ?? WallPatrol.FindWall(this, !left);
		if (wall != null)
		{
			packed.Instantiate<OrganicGun>().MountTo(wall);
			_gunsSpawned++;
		}
	}

	private void SpawnPod() => SpawnScene("res://scenes/enemy/pod.tscn");

	private void SpawnHomer() => SpawnScene("res://scenes/enemy/homer.tscn");

	private void SpawnLoner()
	{
		var packed = ResourceLoader.Load<PackedScene>("res://scenes/enemy/loner.tscn");

		if (packed == null)
		{
			GD.PushWarning("LevelManager: missing res://scenes/enemy/loner.tscn.");
			return;
		}

		Loner loner = packed.Instantiate<Loner>();

		// Grades get tougher as cycles repeat.
		int maxGrade = Mathf.Min(CurrentCycle - 1, 2);
		var grade = (Loner.LonerGrade)_random.RandiRange(0, maxGrade);

		loner.Setup(grade, new Vector2(_random.RandfRange(-30f, 30f), 90f));

		loner.Position = new Vector2(
			_random.RandfRange(SpawnMinX, SpawnMaxX), SpawnTop);

		GetTree().CurrentScene.AddChild(loner);
	}

	private void SpawnMetalAsteroid()
	{
		var packed = ResourceLoader.Load<PackedScene>("res://scenes/enemy/metalasteroid.tscn");

		if (packed == null)
		{
			GD.PushWarning("LevelManager: missing res://scenes/enemy/metalasteroid.tscn.");
			return;
		}

		MetalAsteroid asteroid = packed.Instantiate<MetalAsteroid>();

		var size = (MetalAsteroid.AsteroidSize)_random.RandiRange(0, 2);
		asteroid.Setup(size, new Vector2(_random.RandfRange(-25f, 25f), 120f));

		asteroid.Position = new Vector2(
			_random.RandfRange(SpawnMinX, SpawnMaxX), SpawnTop);

		GetTree().CurrentScene.AddChild(asteroid);
	}
}
