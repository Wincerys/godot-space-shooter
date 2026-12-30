using Godot;

// Granted by the Wingtips pickup. Unlike the Clone escort this is bolted
// rigidly to the ship -- it holds its offset exactly, and fires angled
// outward so a pair widens your effective cone rather than just adding
// more shots up the middle.
//
// Wingtip.png is 4x3 frames of 32x64: frames 0-7 idle, 8-11 destruction.
public partial class Wingtip : Node2D
{
	private const float FireInterval = 0.5f;
	private const float FireAngleDegrees = 9f;
	private const float AnimationFps = 12f;
	private const int FrameColumns = 4;
	private const int FrameRows = 3;
	private const int IdleFrames = 8;

	private Sprite2D _sprite;
	private PackedScene _bulletScene;
	private Player _player;

	private Vector2 _offset;
	private float _angleSign = 1f;
	private float _fireTimer;
	private float _frameTimer;
	private int _frame;

	public void Setup(Player player, Vector2 offset)
	{
		_player = player;
		_offset = offset;

		// Fire away from the ship's centreline.
		_angleSign = Mathf.Sign(offset.X);

		if (Mathf.IsZeroApprox(_angleSign))
			_angleSign = 1f;
	}

	public override void _Ready()
	{
		if (IsInstanceValid(_player))
			GlobalPosition = _player.GlobalPosition + _offset;
		_sprite = GetNode<Sprite2D>("WingtipSprite");
		_sprite.Hframes = FrameColumns;
		_sprite.Vframes = FrameRows;

		_bulletScene = ResourceLoader.Load<PackedScene>(
			"res://scenes/projectiles/Bullet.tscn");

		_fireTimer = (float)GD.RandRange(0.0, FireInterval);
	}

	public override void _PhysicsProcess(double delta)
	{
		if (!IsInstanceValid(_player) || _player.Lives <= 0)
		{
			QueueFree();
			return;
		}

		// Hard-locked to the ship, no lag.
		GlobalPosition = _player.GlobalPosition + _offset;

		Animate((float)delta);
		UpdateFiring((float)delta);
	}

	private void UpdateFiring(float delta)
	{
		if (!Input.IsActionPressed("fire_primary"))
			return;

		_fireTimer -= delta;

		if (_fireTimer > 0f)
			return;

		Bullet bullet = _bulletScene.Instantiate<Bullet>();
		bullet.GlobalPosition = GlobalPosition;
		bullet.Direction = Vector2.Up.Rotated(
			Mathf.DegToRad(FireAngleDegrees * _angleSign));

		GetTree().CurrentScene.AddChild(bullet);
		_fireTimer = FireInterval;
	}

	private void Animate(float delta)
	{
		_frameTimer += delta;

		if (_frameTimer < 1f / AnimationFps)
			return;

		_frameTimer = 0f;
		_frame = (_frame + 1) % IdleFrames;
		_sprite.Frame = _frame;
	}
}
