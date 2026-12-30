using Godot;

// Player missile for the permanent PUMissil upgrade. Hits harder and
// flies slower than a bullet, so it reads as its own weapon.
//
// Extends Bullet deliberately: Enemy.OnAreaEntered tests for `is Bullet`,
// so inheriting means missiles deal damage through the existing
// collision path with no change to Enemy.cs.
//
// missile.png is 2 animation frames wide by 3 colour rows tall; Tier
// picks the row (0 red, 1 green, 2 blue) and the two frames animate.
public partial class Missile : Bullet
{
	private const float MissileSpeed = 520f;
	private const float AnimationFps = 14f;
	private const int FrameColumns = 2;
	private const int FrameRows = 3;

	[Export(PropertyHint.Range, "0,2,1")] public int Tier { get; set; } = 0;

	private Sprite2D _sprite;
	private float _frameTimer;
	private int _animFrame;

	public override void _Ready()
	{
		Damage = 3;

		_sprite = GetNode<Sprite2D>("MissileSprite");
		_sprite.Hframes = FrameColumns;
		_sprite.Vframes = FrameRows;

		Direction = Direction.IsZeroApprox() ? Vector2.Up : Direction.Normalized();

		// The art faces up; Godot's zero angle points right, so add a
		// half-pi to line the sprite up with its flight path.
		Rotation = Direction.Angle() + Mathf.Pi / 2f;

		UpdateFrame();
	}

	public override void _PhysicsProcess(double delta)
	{
		Position += Direction * MissileSpeed * (float)delta;
		Animate((float)delta);

		if (Position.Y < -60f || Position.Y > 820f ||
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
		_animFrame = (_animFrame + 1) % FrameColumns;
		UpdateFrame();
	}

	private void UpdateFrame()
	{
		int row = Mathf.Clamp(Tier, 0, FrameRows - 1);
		_sprite.Frame = row * FrameColumns + _animFrame;
	}
}