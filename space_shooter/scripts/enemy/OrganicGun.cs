using Godot;

// Wall-mounted turret. The art has a flat base on the left and a muzzle
// on the right, so it's drawn to sit against a wall firing across the
// screen -- it was never meant to float in open space.
//
// GShoot.png has two eight-frame charge cycles, one for each wall. The muzzle glow grows
// toward the shot. Rather than looping them at a fixed rate, the frame
// is driven by how close the next shot is, so the animation *is* the
// telegraph.
public partial class OrganicGun : Enemy
{
	public enum MountSide
	{
		Left,
		Right
	}

	private const int FrameColumns = 4;
	private const int FrameRows = 4;
	private const int FramesPerSide = FrameColumns * FrameRows / 2;

	private const float WallInset = 34f;
	private const float LeftWall = WallInset;
	private const float RightWall = 960f - WallInset;
	private const float MuzzleOffset = 28f;

	private const float MinimumTargetDistance = 90f;
	private const int BurstSize = 3;
	private const float BurstGap = 0.16f;

	[Export] public MountSide Side { get; set; } = MountSide.Left;
	[Export] public float ShotInterval { get; set; } = 2.8f;
	[Export] public int BulletDamage { get; set; } = 10;
	[Export] public float BulletSpeed { get; set; } = 300f;


	private Sprite2D _sprite;
	private PackedScene _enemyBulletScene;
	private PackedScene _explosionScene;
	private Player _player;

	private float _shotTimer;
	private int _burstRemaining;
	private float _burstTimer;
	private float _facing = 1f;
	private WallPatrol _wallPatrol;

	public void MountTo(ForegroundObstacle wall)
	{
		Side = wall.GlobalPosition.X < 480f ? MountSide.Left : MountSide.Right;
		// The base reaches nearly half a frame behind the centre. Scale the
		// attachment clearance with the sprite and support its full height.
		_wallPatrol = new WallPatrol(wall, Side == MountSide.Left,
			28f * Mathf.Abs(Scale.X), 28f * Mathf.Abs(Scale.Y));
		wall.AddChild(this);
	}

	public void Setup(MountSide side)
	{
		Side = side;
	}

	public override void _Ready()
	{
		MaxHealth = 6;
		Points = 12000;
		ContactDamage = 25;

		_sprite = GetNode<Sprite2D>("GunSprite");
		_sprite.Texture = ResourceLoader.Load<Texture2D>("res://assets/24bit/GShoot.png");
		_sprite.Hframes = FrameColumns;
		_sprite.Vframes = FrameRows;

		// Each half of the sheet already faces the appropriate wall.
		_facing = Side == MountSide.Left ? 1f : -1f;
		_sprite.Frame = Side == MountSide.Left ? 0 : FramesPerSide;

		base._Ready();
		AddToGroup("wall_crawlers");

		// Snap flush against its wall, keeping whatever Y it spawned at.
		Position = new Vector2(Side == MountSide.Left ? LeftWall : RightWall, Position.Y);
		_wallPatrol?.Move(this, 0f, 0f);
		_wallPatrol?.AlignToSurface(this, _sprite);

		_enemyBulletScene = ResourceLoader.Load<PackedScene>(
			"res://scenes/projectiles/enemybullet.tscn");
		_explosionScene = ResourceLoader.Load<PackedScene>(
			"res://scenes/effects/explosion.tscn");

		_player = GetTree().GetFirstNodeInGroup("player") as Player;
		_shotTimer = (float)GD.RandRange(1.0, 2.2);
	}

	public override void _PhysicsProcess(double delta)
	{
		float dt = (float)delta;

		if (_wallPatrol != null)
			_wallPatrol.Move(this, 0f, dt);

		if (_wallPatrol == null && Position.Y > 850f)
		{
			QueueFree();
			return;
		}

		UpdateShooting(dt);
		UpdateChargeFrame();
	}

	private void UpdateShooting(float delta)
	{
		// A started burst always finishes, so it can't be cancelled
		// halfway by the player stepping out of range.
		if (_burstRemaining > 0)
		{
			_burstTimer -= delta;

			if (_burstTimer <= 0f)
			{
				FireAimedBullet();
				_burstRemaining--;
				_burstTimer = BurstGap;
			}

			return;
		}

		if (!CanEngage())
		{
			_shotTimer = Mathf.Max(_shotTimer, 0.8f);
			return;
		}

		_shotTimer -= delta;

		if (_shotTimer > 0f)
			return;

		_burstRemaining = BurstSize;
		_burstTimer = 0f;
		_shotTimer = ShotInterval;
	}

	private bool CanEngage()
	{
		return !IsDying
			&& IsInstanceValid(_player)
			&& _player.Lives > 0
			&& GetViewportRect().Grow(-16f).HasPoint(GlobalPosition)
			&& GlobalPosition.DistanceTo(_player.GlobalPosition) >= MinimumTargetDistance;
	}

	private void FireAimedBullet()
	{
		if (!IsInstanceValid(_player))
			return;

		EnemyBullet bullet = _enemyBulletScene.Instantiate<EnemyBullet>();
		bullet.BlocksStageClear = false;
		bullet.Damage = BulletDamage;
		bullet.Speed = BulletSpeed;

		Vector2 outward = new Vector2(_facing, 0f).Rotated(_sprite.GlobalRotation);
		Vector2 muzzle = GlobalPosition + outward * (MuzzleOffset * Mathf.Abs(GlobalScale.X));
		Vector2 toPlayer = (_player.GlobalPosition - muzzle).Normalized();

		// Never fire back into its own wall -- clamp the shot to the
		// half-circle facing out from the mount.
		float forward = toPlayer.Dot(outward);
		if (forward < 0.1f)
			toPlayer = (toPlayer + outward * (0.35f - forward)).Normalized();

		bullet.Direction = toPlayer;

		Node scene = GetTree().CurrentScene;
		bullet.Position = scene is Node2D parent ? parent.ToLocal(muzzle) : muzzle;
		scene.AddChild(bullet);
	}

	// Frame follows the countdown to the next shot, so the glow peaks
	// exactly as it fires.
	private void UpdateChargeFrame()
	{
		float interval = Mathf.Max(0.1f, ShotInterval);
		float charge = 1f - Mathf.Clamp(_shotTimer / interval, 0f, 1f);

		// Hold at full glow while a burst is going out.
		if (_burstRemaining > 0)
			charge = 1f;

		int firstFrame = Side == MountSide.Left ? 0 : FramesPerSide;
		_sprite.Frame = firstFrame + Mathf.Clamp(
			Mathf.FloorToInt(charge * FramesPerSide), 0, FramesPerSide - 1);
	}

	protected override void Die()
	{
		HandleDeath();

		Explosion explosion = _explosionScene.Instantiate<Explosion>();
		GetTree().CurrentScene.AddChild(explosion);
		explosion.GlobalPosition = GlobalPosition;

		QueueFree();
	}
}
