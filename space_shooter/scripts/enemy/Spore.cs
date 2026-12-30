using Godot;

// Small, fast, fragile. Spawned in a burst when a Pod dies, and picks a
// random one of the four spore skins so a burst doesn't look uniform.
public partial class Spore : Enemy
{
	private const float AnimationFps = 16f;
	private const int FrameColumns = 4;
	private const int FrameRows = 2;

	private static readonly string[] Skins =
	{
		"res://assets/24bit/SporesA.png",
		"res://assets/24bit/SporesB.png",
		"res://assets/24bit/SporesC.png",
		"res://assets/24bit/SporesD.png"
	};

	private Sprite2D _sprite;
	private Vector2 _velocity = Vector2.Down * 150f;
	private float _frameTimer;

	public void Setup(Vector2 velocity)
	{
		_velocity = velocity;
	}

	public override void _Ready()
	{
		MaxHealth = 1;
		Points = 3000;
		ContactDamage = 10;

		// Spores come from an already-generous Pod kill, so don't let
		// the burst turn into a shower of extra pickups.
		PowerUpDropChance = 0f;
		CanDropLife = false;

		_sprite = GetNode<Sprite2D>("SporeSprite");
		_sprite.Texture = ResourceLoader.Load<Texture2D>(
			Skins[GD.RandRange(0, Skins.Length - 1)]);
		_sprite.Hframes = FrameColumns;
		_sprite.Vframes = FrameRows;

		base._Ready();
	}

	public override void _PhysicsProcess(double delta)
	{
		Position += _velocity * (float)delta;
		Animate((float)delta);

		if (Position.Y > 850f || Position.Y < -100f ||
			Position.X < -100f || Position.X > 1060f)
		{
			QueueFree();
		}
	}

	private void Animate(float delta)
	{
		_frameTimer += delta;

		if (_frameTimer < 1f / AnimationFps)
			return;

		_frameTimer = 0f;
		_sprite.Frame = (_sprite.Frame + 1) % (FrameColumns * FrameRows);
	}
}
