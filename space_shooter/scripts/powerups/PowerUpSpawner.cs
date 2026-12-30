using Godot;

public partial class PowerUpSpawner : Node2D
{
	// Kept deliberately long -- enemy kills are meant to be the main
	// source of power-ups now, this is just an occasional bonus.
	[Export] public float MinSpawnInterval { get; set; } = 25f;
	[Export] public float MaxSpawnInterval { get; set; } = 45f;
	[Export] public float SpawnY { get; set; } = -40f;
	[Export] public float MinSpawnX { get; set; } = 64f;
	[Export] public float MaxSpawnX { get; set; } = 896f;

	private static readonly PackedScene PowerUpScene =
		ResourceLoader.Load<PackedScene>("res://scenes/powerups/PowerUp.tscn");

	// Life is deliberately excluded -- only ever drops from enemy kills
	// (rarely), never from this passive field spawner.
	private static readonly PowerUpType[] SpawnableTypes =
	{
		PowerUpType.Weapon,
		PowerUpType.Shield,
		PowerUpType.Score,
		PowerUpType.Speed,
		PowerUpType.Dive,
		PowerUpType.Invulnerability,
		PowerUpType.Laser,
		PowerUpType.Missile,
		PowerUpType.Clone,
		PowerUpType.Wingtip
	};

	private Timer _spawnTimer;

	public override void _Ready()
	{
		_spawnTimer = new Timer { OneShot = true };
		AddChild(_spawnTimer);
		_spawnTimer.Timeout += OnSpawnTimeout;

		ScheduleNextSpawn();
	}

	private void ScheduleNextSpawn()
	{
		float wait = (float)GD.RandRange(MinSpawnInterval, MaxSpawnInterval);
		_spawnTimer.Start(wait);
	}

	private void OnSpawnTimeout()
	{
		SpawnRandomPowerUp();
		ScheduleNextSpawn();
	}

	private void SpawnRandomPowerUp()
	{
		var powerUp = PowerUpScene.Instantiate<PowerUp>();
		powerUp.Type = SpawnableTypes[GD.RandRange(0, SpawnableTypes.Length - 1)];

		Vector2 spawnPosition = new Vector2(
			(float)GD.RandRange(MinSpawnX, MaxSpawnX),
			SpawnY
		);
		Node scene = GetTree().CurrentScene;
		powerUp.Position = scene is Node2D parent ? parent.ToLocal(spawnPosition) : spawnPosition;
		scene.AddChild(powerUp);
	}
}
