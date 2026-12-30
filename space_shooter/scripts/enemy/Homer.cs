using Godot;

// A spiked mine. Drifts in slowly, then locks on and accelerates toward
// the player. Tough and dangerous if ignored -- it only stops when
// destroyed or when it leaves the screen.
public partial class Homer : Enemy
{
	private const float DriftSpeed = 70f;
	private const float SeekAcceleration = 260f;
	private const float MaxSeekSpeed = 320f;
	private const float ArmingDelay = 0.8f;
	private const float AnimationFps = 14f;
	private const int FrameColumns = 4;
	private const int FrameRows = 4;
	private const int DeathShotCount = 8;

	[Export] public float BulletSpeed { get; set; } = 260f;

	// Stops steering once this close, so it commits to a final run
	// instead of orbiting a player who sidesteps at the last moment.
	private const float CommitDistance = 60f;

	private Sprite2D _sprite;
	private PackedScene _explosionScene;
	private PackedScene _homingProjectileScene;
	private Player _player;

	private Vector2 _velocity = Vector2.Down * DriftSpeed;
	private float _age;
	private float _frameTimer;
	private bool _committed;

	public override void _Ready()
	{
		MaxHealth = 6;
		Points = 9000;
		ContactDamage = 25;

		_sprite = GetNode<Sprite2D>("HomerSprite");
		_sprite.Texture = ResourceLoader.Load<Texture2D>("res://assets/24bit/Homing.png");
		_sprite.Hframes = FrameColumns;
		_sprite.Vframes = FrameRows;

		base._Ready();

		_player = GetTree().GetFirstNodeInGroup("player") as Player;
		_homingProjectileScene = ResourceLoader.Load<PackedScene>(
			"res://scenes/projectiles/homingprojectile.tscn");
		_explosionScene = ResourceLoader.Load<PackedScene>(
			"res://scenes/effects/explosion.tscn");
	}

	public override void _PhysicsProcess(double delta)
	{
		float dt = (float)delta;
		_age += dt;

		Steer(dt);
		Position += _velocity * dt;
		Animate(dt);

		if (Position.Y > 850f || Position.Y < -200f ||
			Position.X < -150f || Position.X > 1110f)
		{
			QueueFree();
		}
	}

	private void FireDeathVolley(Vector2 origin)
	{
		Node scene = GetTree().CurrentScene;
		for (int i = 0; i < DeathShotCount; i++)
		{
			HomingProjectile bullet = _homingProjectileScene.Instantiate<HomingProjectile>();
			bullet.Speed = BulletSpeed;
			bullet.Direction = Vector2.FromAngle(Mathf.Tau * i / DeathShotCount);
			bullet.Position = scene is Node2D parent ? parent.ToLocal(origin) : origin;
			scene.AddChild(bullet);
		}
	}

	private void Steer(float delta)
	{
		// Brief drift before arming, so it can't spawn directly on top
		// of the player and instantly home in.
		if (_age < ArmingDelay || _committed || IsDying ||
			!IsInstanceValid(_player) || _player.Lives <= 0)
		{
			return;
		}

		Vector2 toPlayer = _player.GlobalPosition - GlobalPosition;

		if (toPlayer.Length() <= CommitDistance)
		{
			_committed = true;
			return;
		}

		_velocity += toPlayer.Normalized() * SeekAcceleration * delta;
		_velocity = _velocity.LimitLength(MaxSeekSpeed);
	}

	private void Animate(float delta)
	{
		_frameTimer += delta;

		if (_frameTimer < 1f / AnimationFps)
			return;

		_frameTimer = 0f;
		_sprite.Frame = (_sprite.Frame + 1) % (FrameColumns * FrameRows);
	}

	protected override void Die()
	{
		HandleDeath();
		FireDeathVolley(GlobalPosition);

		Explosion explosion = _explosionScene.Instantiate<Explosion>();
		GetTree().CurrentScene.AddChild(explosion);
		explosion.GlobalPosition = GlobalPosition;

		QueueFree();
	}
}
