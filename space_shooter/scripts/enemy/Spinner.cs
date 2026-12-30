using Godot;

// Small, fast, fragile. Weaves as it descends and comes in three skins
// (green orb, yellow orb, organic claw) picked at random, so a wave of
// them doesn't look uniform.
//
// spinners.png is 8x3 frames of 16x16 -- one 8-frame spin cycle per row.
public partial class Spinner : Enemy
{
	private const float DownSpeed = 220f;
	private const float WeaveSpeed = 4f;
	private const float WeaveDistance = 55f;
	private const float AnimationFps = 18f;
	private const int FrameColumns = 8;
	private const int FrameRows = 3;

	private Sprite2D _sprite;

	private int _skinRow;
	private float _startX;
	private bool _startCaptured;
	private float _phase;
	private float _time;
	private float _frameTimer;
	private int _spinFrame;

	public void Setup(float phase)
	{
		_phase = phase;
	}

	public override void _Ready()
	{
		MaxHealth = 1;
		Points = 1000;
		PowerUpDropChance = 0.02f;
		ContactDamage = 15;

		_sprite = GetNode<Sprite2D>("SpinnerSprite");
		_sprite.Texture = ResourceLoader.Load<Texture2D>("res://assets/24bit/spinners.png");
		_sprite.Hframes = FrameColumns;
		_sprite.Vframes = FrameRows;

		_skinRow = GD.RandRange(0, FrameRows - 1);
		_sprite.Frame = _skinRow * FrameColumns;

		base._Ready();
	}

	public override void _PhysicsProcess(double delta)
	{
		float dt = (float)delta;

		// Captured on the first physics frame rather than in _Ready:
		// _Ready fires on AddChild, which may be before the spawner has
		// positioned this node, and a start of 0 would weave the whole
		// wave around the left edge of the screen.
		if (!_startCaptured)
		{
			_startX = Position.X;
			_startCaptured = true;
		}

		_time += dt;

		Position = new Vector2(
			_startX + Mathf.Sin(_time * WeaveSpeed + _phase) * WeaveDistance,
			Position.Y + DownSpeed * dt);

		Animate(dt);

		if (Position.Y > 820f)
			QueueFree();
	}

	private void Animate(float delta)
	{
		_frameTimer += delta;

		if (_frameTimer < 1f / AnimationFps)
			return;

		_frameTimer = 0f;
		_spinFrame = (_spinFrame + 1) % FrameColumns;

		// Stay within this spinner's own skin row.
		_sprite.Frame = _skinRow * FrameColumns + _spinFrame;
	}
}
