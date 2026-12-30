using Godot;

// Escort granted by the Clone pickup. Trails the player at an offset
// with a bit of lag so it swings behind during hard turns, and fires
// straight up on its own timer.
//
// clone.png is 4x5 frames of 32x32: frames 0-15 are the idle rotation,
// 16-19 are the fade-out used when the escort is lost.
public partial class CloneDrone : Node2D
{
	private const float FollowLag = 7f;
	private const float FireInterval = 0.45f;
	private const float AnimationFps = 14f;
	private const int FrameColumns = 4;
	private const int IdleFrames = 16;
	private const int TotalFrames = 20;

	private Sprite2D _sprite;
	private Sprite2D _jet;
	private PackedScene _bulletScene;
	private Player _player;

	private Vector2 _offset;
	private float _fireTimer;
	private float _frameTimer;
	private int _frame;

	public void Setup(Player player, Vector2 offset)
	{
		_player = player;
		_offset = offset;
	}

	public override void _Ready()
	{
		_sprite = GetNode<Sprite2D>("CloneSprite");
		_sprite.Hframes = FrameColumns;
		_sprite.Vframes = TotalFrames / FrameColumns;

		// Optional -- the escort still works without its jet sprite.
		_jet = GetNodeOrNull<Sprite2D>("CloneJet");

		if (_jet != null)
			_jet.Hframes = 2;

		_bulletScene = ResourceLoader.Load<PackedScene>(
			"res://scenes/projectiles/Bullet.tscn");

		// Stagger so multiple escorts don't fire in lockstep.
		_fireTimer = (float)GD.RandRange(0.0, FireInterval);

		if (_player != null)
			GlobalPosition = _player.GlobalPosition + _offset;
	}

	public override void _PhysicsProcess(double delta)
	{
		float dt = (float)delta;

		if (!IsInstanceValid(_player) || _player.Lives <= 0)
		{
			QueueFree();
			return;
		}

		// Lerp toward the target slot rather than snapping, so the
		// escort reads as a separate craft following the ship.
		Vector2 target = _player.GlobalPosition + _offset;
		GlobalPosition = GlobalPosition.Lerp(target, 1f - Mathf.Exp(-FollowLag * dt));

		Animate(dt);
		UpdateFiring(dt);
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
		bullet.Direction = Vector2.Up;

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

		if (_jet != null)
			_jet.Frame = _frame % 2;
	}
}
