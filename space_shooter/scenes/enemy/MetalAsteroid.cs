using Godot;

public partial class MetalAsteroid : Area2D
{
	public enum AsteroidSize
	{
		Large,
		Medium,
		Small
	}

	private const float Speed = 120f;
	private const float AnimationFps = 12f;
	private const int ContactDamage = 20;

	private AsteroidSize _size = AsteroidSize.Large;
	private Vector2 _velocity = Vector2.Down * Speed;

	private Sprite2D _sprite;
	private CollisionShape2D _collision;

	private float _frameTimer;

	public void Setup(AsteroidSize size, Vector2 velocity)
	{
		_size = size;
		_velocity = velocity;
	}

	public override void _Ready()
	{
		AddToGroup(LevelManager.ThreatGroup);
		_sprite = GetNode<Sprite2D>("AsteroidSprite");
		_collision = GetNode<CollisionShape2D>("CollisionShape2D");

		ConfigureAsteroid();

		AreaEntered += OnAreaEntered;
		BodyEntered += OnBodyEntered;
	}

	public override void _PhysicsProcess(double delta)
	{
		float speedScale = _size == AsteroidSize.Large ? 0.95f : 0.90f;
		Position += _velocity * speedScale * (float)delta;
		Animate((float)delta);

		if (Position.Y > 850f || Position.X < -150f || Position.X > 1110f)
			QueueFree();
	}

	// Setup
	private void ConfigureAsteroid()
	{
		switch (_size)
		{
			case AsteroidSize.Large:
				SetSprite("res://assets/24bit/MAster96.png", 5, 5);
				SetCollision(42f);
				break;

			case AsteroidSize.Medium:
				SetSprite("res://assets/24bit/MAster64.png", 8, 3);
				SetCollision(28f);
				break;

			case AsteroidSize.Small:
				SetSprite("res://assets/24bit/MAster32.png", 8, 2);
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

	// Bullets
	private void OnAreaEntered(Area2D area)
	{
		if (area is Bullet bullet)
			bullet.QueueFree();
	}

	// Player collision
	private void OnBodyEntered(Node2D body)
	{
		if (body is Player player)
			player.TakeDamageFrom(ContactDamage, GlobalPosition);
	}
}
