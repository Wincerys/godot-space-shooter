using Godot;

public partial class BreakableAsteroid : Enemy
{
	public enum AsteroidSkin
	{
		SAster,
		GAster
	}

	public enum AsteroidSize
	{
		Large,
		Medium,
		Small
	}

	private const float Speed = 200f;
	private const float SplitSpeed = 100f;
	private const float AnimationFps = 12f;

	private AsteroidSkin _skin = AsteroidSkin.SAster;
	private AsteroidSize _size = AsteroidSize.Large;

	private Sprite2D _sprite;
	private CollisionShape2D _collision;

	private PackedScene _asteroidScene;
	private PackedScene _explosionScene;
	private PackedScene _dustScene;

	private Vector2 _velocity = Vector2.Down * Speed;
	private float _frameTimer;

	public void Setup(AsteroidSkin skin, AsteroidSize size)
	{
		_skin = skin;
		_size = size;
		_velocity = Vector2.Down * Speed;
	}

	public void Setup(AsteroidSkin skin, AsteroidSize size, Vector2 velocity)
	{
		_skin = skin;
		_size = size;
		_velocity = velocity;
	}

	public override void _Ready()
	{
		// Asteroids never drop an extra life -- only enemies do.
		CanDropLife = false;

		_sprite = GetNode<Sprite2D>("AsteroidSprite");
		_collision = GetNode<CollisionShape2D>("CollisionShape2D");

		ConfigureAsteroid();
		base._Ready();

		_asteroidScene = ResourceLoader.Load<PackedScene>(
            "res://scenes/enemy/breakableasteroid.tscn"
		);

		_explosionScene = ResourceLoader.Load<PackedScene>(
            "res://scenes/effects/explosion.tscn"
		);

		_dustScene = ResourceLoader.Load<PackedScene>(
            "res://scenes/effects/asteroiddust.tscn"
		);
	}

	public override void _PhysicsProcess(double delta)
	{
		// Keep the original velocity for splitting so the reduction never compounds.
		float speedScale = _size == AsteroidSize.Large ? 0.95f : 0.90f;
		Position += _velocity * speedScale * (float)delta;
		Animate((float)delta);

		if (Position.Y > 850f || Position.X < -150f || Position.X > 1110f)
			QueueFree();
	}

	// Setup
	private void ConfigureAsteroid()
	{
		string skin = _skin == AsteroidSkin.SAster ? "SAster" : "GAster";

		switch (_size)
		{
			case AsteroidSize.Large:
				ContactDamage = 20;
				MaxHealth = 6;
				Points = 7500;
				// Drops come from the parent rock, not the shower of
				// fragments it breaks into. One Large produces 13 kills
				// (1 + 3 Medium + 9 Small), so an even chance across all
				// of them hands out far too many pickups per asteroid.
				PowerUpDropChance = 0.10f;
				SetSprite($"res://assets/24bit/{skin}96.png", 5, 5);
				SetCollision(42f);
				break;

			case AsteroidSize.Medium:
				ContactDamage = 15;
				MaxHealth = 3;
				Points = 3000;
				PowerUpDropChance = 0.03f;
				SetSprite($"res://assets/24bit/{skin}64.png", 8, 3);
				SetCollision(28f);
				break;

			case AsteroidSize.Small:
				ContactDamage = 10;
				MaxHealth = 1;
				Points = 1000;
				PowerUpDropChance = 0f;
				SetSprite($"res://assets/24bit/{skin}32.png", 8, 2);
				SetCollision(14f);
				break;
		}
	}

	private void SetSprite(string path, int hFrames, int vFrames)
	{
		_sprite.Texture = ResourceLoader.Load<Texture2D>(path);
		_sprite.Hframes = hFrames;
		_sprite.Vframes = vFrames;
		_sprite.Frame = 0;
	}

	private void SetCollision(float radius)
	{
		CircleShape2D shape = new();
		shape.Radius = radius;
		_collision.Shape = shape;
	}

	// Animation
	private void Animate(float delta)
	{
		_frameTimer += delta;

		if (_frameTimer < 1f / AnimationFps)
			return;

		_frameTimer = 0f;
		_sprite.Frame = (_sprite.Frame + 1) % (_sprite.Hframes * _sprite.Vframes);
	}

	// Death
	protected override void Die()
	{
		HandleDeath();
		SpawnExplosion();

		if (_size != AsteroidSize.Small)
		{
			SpawnDust();
			Split();
		}

		QueueFree();
	}

	// Split
	private void Split()
	{
		AsteroidSize nextSize = _size == AsteroidSize.Large
			? AsteroidSize.Medium
			: AsteroidSize.Small;

		Vector2[] splitForces =
		{
			new Vector2(-SplitSpeed, 30f),
			new Vector2(0f, 70f),
			new Vector2(SplitSpeed, 30f)
		};

		foreach (Vector2 splitForce in splitForces)
		{
			BreakableAsteroid asteroid =
				_asteroidScene.Instantiate<BreakableAsteroid>();

			asteroid.Setup(
				_skin,
				nextSize,
				_velocity + splitForce
			);

			GetParent().AddChild(asteroid);
			asteroid.GlobalPosition = GlobalPosition;
		}
	}

	// Dust
	private void SpawnDust()
	{
		int amount = _size == AsteroidSize.Large ? 8 : 5;

		for (int i = 0; i < amount; i++)
		{
			AsteroidDust dust = _dustScene.Instantiate<AsteroidDust>();

			float angle = (float)GD.RandRange(0f, Mathf.Tau);
			float speed = (float)GD.RandRange(120f, 240f);

			Vector2 burstVelocity =
				Vector2.FromAngle(angle) * speed +
				_velocity * 0.35f;

			dust.Setup(
				_skin == AsteroidSkin.GAster,
				burstVelocity
			);

			GetTree().CurrentScene.AddChild(dust);
			dust.GlobalPosition = GlobalPosition;
		}
	}

	// Explosion
	private void SpawnExplosion()
	{
		Explosion explosion = _explosionScene.Instantiate<Explosion>();

		GetTree().CurrentScene.AddChild(explosion);
		explosion.GlobalPosition = GlobalPosition;
	}
}
