using Godot;

public class AsteroidSpawner
{
	private readonly Node2D _parent;
	private readonly PackedScene _breakableScene;
	private readonly PackedScene _metalScene;
	private readonly RandomNumberGenerator _random;

	private const float DownSpeed = 120f;
	private const float SideSpeed = 45f;

	public AsteroidSpawner(Node2D parent, RandomNumberGenerator random)
	{
		_parent = parent;
		_random = random;

		_breakableScene = ResourceLoader.Load<PackedScene>(
			"res://scenes/enemy/breakableasteroid.tscn"
		);

		_metalScene = ResourceLoader.Load<PackedScene>(
			"res://scenes/enemy/metalasteroid.tscn"
		);
	}

	// Spawn one asteroid; LevelManager owns timing and stops when its scene exits.
	public void Spawn(float metalChance = 0.33f)
	{
		if (_random.Randf() < metalChance)
			SpawnMetal();
		else
			SpawnBreakable();
	}

	private void SpawnBreakable()
	{
		BreakableAsteroid asteroid =
			_breakableScene.Instantiate<BreakableAsteroid>();

		asteroid.Setup(
			RandomSkin(),
			RandomBreakableSize(),
			RandomVelocity()
		);

		asteroid.Position = RandomPosition();
		_parent.AddChild(asteroid);
	}

	private void SpawnMetal()
	{
		MetalAsteroid asteroid =
			_metalScene.Instantiate<MetalAsteroid>();

		asteroid.Setup(
			RandomMetalSize(),
			RandomVelocity()
		);

		asteroid.Position = RandomPosition();
		_parent.AddChild(asteroid);
	}

	// Position
	private Vector2 RandomPosition()
	{
		return new Vector2(
			_random.RandfRange(64f, 896f),
			_random.RandfRange(-180f, -80f)
		);
	}

	// Mostly straight down
	private Vector2 RandomVelocity()
	{
		int direction = _random.RandiRange(1, 5);

		if (direction == 1)
			return new Vector2(-SideSpeed, DownSpeed);

		if (direction == 2)
			return new Vector2(SideSpeed, DownSpeed);

		return new Vector2(0f, DownSpeed);
	}

	// 50% small, 25% medium, 25% large
	private int RandomSize()
	{
		int roll = _random.RandiRange(1, 100);

		if (roll <= 50)
			return 2;

		if (roll <= 75)
			return 1;

		return 0;
	}

	private BreakableAsteroid.AsteroidSize RandomBreakableSize()
	{
		return (BreakableAsteroid.AsteroidSize)RandomSize();
	}

	private MetalAsteroid.AsteroidSize RandomMetalSize()
	{
		return (MetalAsteroid.AsteroidSize)RandomSize();
	}

	private BreakableAsteroid.AsteroidSkin RandomSkin()
	{
		return _random.RandiRange(0, 1) == 0
			? BreakableAsteroid.AsteroidSkin.SAster
			: BreakableAsteroid.AsteroidSkin.GAster;
	}
}
