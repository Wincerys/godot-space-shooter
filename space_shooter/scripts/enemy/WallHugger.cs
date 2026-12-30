using Godot;

// Patrols side scenery and screen borders independently of scrolling sections.
public partial class WallHugger : Enemy
{
	public enum HugSide
	{
		Left,
		Right
	}

	private const float AnimationFps = 12f;
	private const int FrameColumns = 7;
	private const int FrameRows = 4;
	private const int FramesPerSide = FrameColumns * FrameRows / 2;
	private int _animationFrame;

	private const float EdgeInset = 40f;
	private const float LeftEdge = EdgeInset;
	private const float RightEdge = 960f - EdgeInset;

	[Export] public HugSide Side { get; set; } = HugSide.Left;
	[Export] public float Speed { get; set; } = 130f;
	[Export] public float ShotInterval { get; set; } = 3.5f;
	[Export] public float BulletSpeed { get; set; } = 300f;
	[Export] public int BulletDamage { get; set; } = 10;
	private PackedScene _bulletScene;
	private float _shotTimer;

	private Sprite2D _sprite;
	private PackedScene _explosionScene;

	private float _frameTimer;
	private WallPatrol _wallPatrol;
	private float _direction = 1f;
	private float _visibleTime;
	private const float SurfaceUpdateInterval = 0.05f;
	private float _surfaceTimer;
	private float _surfaceAngle;
	private float _surfaceX;
	private ForegroundScenery _scenery;

	public void MountTo(ForegroundObstacle wall)
	{
		Side = wall.GlobalPosition.X < 480f ? HugSide.Left : HugSide.Right;
		_wallPatrol = new WallPatrol(wall, Side == HugSide.Left);
		wall.AddChild(this);
		Reparent(GetTree().CurrentScene, true);
		_wallPatrol = null;
		FollowSurface(0f);
	}

	public void Setup(HugSide side)
	{
		Side = side;
	}

	public override void _Ready()
	{
		MaxHealth = 5;
		Points = 11000;
		ContactDamage = 25;

		_sprite = GetNode<Sprite2D>("HuggerSprite");
		_sprite.Texture = ResourceLoader.Load<Texture2D>("res://assets/24bit/wallhugger.png");
		_sprite.Hframes = FrameColumns;
		_sprite.Vframes = FrameRows;

		base._Ready();
		AddToGroup("wall_crawlers");
		_scenery = GetTree().GetFirstNodeInGroup("foreground_scenery") as ForegroundScenery;
		_bulletScene = ResourceLoader.Load<PackedScene>("res://scenes/projectiles/enemybullet.tscn");
		_shotTimer = (float)GD.RandRange(1.5, 3.5);

		_explosionScene = ResourceLoader.Load<PackedScene>(
			"res://scenes/effects/explosion.tscn");

		// Snap onto its wall so it always starts flush with the edge.
		Position = new Vector2(Side == HugSide.Left ? LeftEdge : RightEdge, Position.Y);
		_wallPatrol?.Move(this, Speed, 0f);
		// The first animation strip has its gripping legs pointing right.
		_sprite.Rotation = Side == HugSide.Left ? Mathf.Pi : 0f;
		UpdateSpriteFrame();
	}

	public override void _PhysicsProcess(double delta)
	{
		float dt = (float)delta;
		Vector2 position = GlobalPosition;
		if (position.Y >= 0f && position.Y <= 720f) _visibleTime += dt;
		bool leaving = _visibleTime >= 30f;
		if (leaving || position.Y <= 64f) _direction = 1f;
		else if (position.Y >= 640f) _direction = -1f;
		float targetY = position.Y + _direction * Mathf.Min(Speed, 70f) * dt;
		foreach (Node node in GetTree().GetNodesInGroup("wall_crawlers"))
		{
			if (node == this || node is not WallHugger other || other.IsQueuedForDeletion() ||
				(other.GlobalPosition.X < 480f) != (Side == HugSide.Left)) continue;
			float otherY = other.GlobalPosition.Y;
			if (_direction > 0f && otherY >= position.Y)
				targetY = Mathf.Min(targetY, Mathf.Max(position.Y, otherY - 72f));
			if (_direction < 0f && otherY <= position.Y)
				targetY = Mathf.Max(targetY, Mathf.Min(position.Y, otherY + 72f));
		}
		if (Mathf.IsEqualApprox(targetY, position.Y)) _direction = -_direction;
		position.Y = targetY;
		GlobalPosition = position;
		FollowSurface(dt);
		Animate(dt);
		UpdateShooting(dt);
		if (position.Y > 820f) QueueFree();
	}

	private void FollowSurface(float delta)
	{
		_surfaceTimer -= delta;
		if (delta <= 0f || _surfaceTimer <= 0.0001f)
		{
			_surfaceTimer = SurfaceUpdateInterval;
			SampleSurface();
		}
		float blend = delta <= 0f ? 1f : 1f - Mathf.Exp(-25f * delta);
		_sprite.Rotation = Mathf.LerpAngle(_sprite.Rotation, _surfaceAngle, blend);
		GlobalPosition = new Vector2(Mathf.Lerp(GlobalPosition.X, _surfaceX, blend), GlobalPosition.Y);
	}

	private void SampleSurface()
	{
		float y = GlobalPosition.Y;
		float span = 26f * Mathf.Abs(GlobalScale.Y);
		float slope = (SurfaceEdgeX(y + span) - SurfaceEdgeX(y - span)) / (2f * span);
		_surfaceAngle = (Side == HugSide.Left ? Mathf.Pi : 0f) - Mathf.Atan(slope);

		bool left = Side == HugSide.Left;
		float x = left ? float.NegativeInfinity : float.PositiveInfinity;
		// Fit the rotated line of feet to the wall, so tilting doesn't bury
		// one end or leave the whole crawler hovering away from the slope.
		for (int sample = -2; sample <= 2; sample++)
		{
			Vector2 foot = new Vector2(28f * Mathf.Abs(GlobalScale.X), sample * span / 2f)
				.Rotated(_surfaceAngle);
			float candidate = SurfaceEdgeX(y + foot.Y) - foot.X;
			x = left ? Mathf.Max(x, candidate) : Mathf.Min(x, candidate);
		}
		_surfaceX = x;
	}

	private float SurfaceEdgeX(float y)
	{
		bool left = Side == HugSide.Left;
		if (IsInstanceValid(_scenery))
			return _scenery.SmoothEdgeX(left, y);
		float edge = left ? 0f : GetViewportRect().Size.X;
		foreach (Node node in GetTree().GetNodesInGroup("foreground"))
		{
			if (node is not ForegroundObstacle wall || !wall.IsSideWall || wall.IsQueuedForDeletion() ||
				(wall.GlobalPosition.X < 480f) != left) continue;
			foreach (Node child in wall.GetChildren())
			{
				if (child is not CollisionPolygon2D shape) continue;
				Vector2[] polygon = shape.Polygon;
				for (int i = 0; i < polygon.Length; i++)
				{
					Vector2 a = shape.ToGlobal(polygon[i]);
					Vector2 b = shape.ToGlobal(polygon[(i + 1) % polygon.Length]);
					if ((a.Y <= y && b.Y > y) || (b.Y <= y && a.Y > y))
					{
						float x = Mathf.Lerp(a.X, b.X, (y - a.Y) / (b.Y - a.Y));
						edge = left ? Mathf.Max(edge, x) : Mathf.Min(edge, x);
					}
				}
			}
		}
		return edge;
	}

	private void UpdateShooting(float delta)
	{
		if (IsDying || !GetViewportRect().Grow(-24f).HasPoint(GlobalPosition))
			return;
		if (GetTree().GetFirstNodeInGroup("player") is not Player player || player.Lives <= 0)
			return;
		_shotTimer -= delta;
		if (_shotTimer > 0f) return;
		_shotTimer = Mathf.Max(0.2f, ShotInterval);
		// The sprite's local +X points into the wall; shoot the opposite way.
		Vector2 direction = Vector2.Left.Rotated(_sprite.GlobalRotation);
		EnemyBullet bullet = _bulletScene.Instantiate<EnemyBullet>();
		bullet.BlocksStageClear = false;
		bullet.Damage = BulletDamage;
		bullet.Speed = BulletSpeed;
		bullet.Direction = direction;
		Vector2 muzzle = GlobalPosition + direction * (32f * Mathf.Abs(GlobalScale.X));
		Node scene = GetTree().CurrentScene;
		bullet.Position = scene is Node2D parent ? parent.ToLocal(muzzle) : muzzle;
		scene.AddChild(bullet);
	}

	private void UpdateSpriteFrame()
	{
		// Stay within one animation strip, rotated toward the assigned wall.
		_sprite.Frame = _animationFrame;
	}

	private void Animate(float delta)
	{
		_frameTimer += delta;

		if (_frameTimer < 1f / AnimationFps)
			return;

		_frameTimer = 0f;
		_animationFrame = (_animationFrame + 1) % FramesPerSide;
		UpdateSpriteFrame();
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
