using Godot;

// A large armoured pod. Slow and very tough, and on death it bursts
// into a loose cluster of Spores that slowly scatters downward.
// Works as a mid-level set piece between the regular waves and the boss.
public partial class Pod : Enemy
{
	private const float DriftSpeed = 90f;
	private const float SideSpeed = 20f;
	private const float SideInset = 80f;
	private const float AnimationFps = 10f;
	private const int FrameColumns = 6;
	private const int FrameRows = 4;
	private const int SporeCount = 12;
	private const float SporeSpacing = 20f;
	private const float SporeDownSpeed = 90f;
	private const float SporeScatterRate = 0.6f;

	private Sprite2D _sprite;
	private CollisionShape2D _collision;
	private PackedScene _explosionScene;
	private PackedScene _sporeScene;

	private float _frameTimer;
	private float _sideDirection;

	public override void _Ready()
	{
		MaxHealth = 24;
		Points = 40000;
		ContactDamage = 35;

		_sprite = GetNode<Sprite2D>("PodSprite");
		_sprite.Texture = ResourceLoader.Load<Texture2D>("res://assets/24bit/pod.png");
		_sprite.Hframes = FrameColumns;
		_sprite.Vframes = FrameRows;

		_collision = GetNode<CollisionShape2D>("CollisionShape2D");
		_collision.Shape = new CircleShape2D { Radius = 42f };

		base._Ready();
		_sideDirection = Position.X < GetViewportRect().Size.X / 2f ? 1f : -1f;

		_explosionScene = ResourceLoader.Load<PackedScene>(
			"res://scenes/effects/explosion.tscn");
		_sporeScene = ResourceLoader.Load<PackedScene>(
			"res://scenes/enemy/spore.tscn");
	}

	public override void _PhysicsProcess(double delta)
	{
		Position += new Vector2(_sideDirection * SideSpeed, DriftSpeed) * (float)delta;
		float rightEdge = GetViewportRect().Size.X - SideInset;
		if (Position.X <= SideInset || Position.X >= rightEdge)
		{
			Position = new Vector2(Mathf.Clamp(Position.X, SideInset, rightEdge), Position.Y);
			_sideDirection = Position.X <= SideInset ? 1f : -1f;
		}
		Animate((float)delta);

		if (Position.Y > 900f)
			QueueFree();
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
		SpawnExplosion();
		BurstIntoSpores();

		QueueFree();
	}

	private void BurstIntoSpores()
	{
		if (_sporeScene == null)
			return;

		Vector2[] offsets = new Vector2[SporeCount];
		float outerRadius = 0f;
		for (int i = 0; i < SporeCount; i++)
		{
			// Pack random neighbours close together without rows or columns.
			// The outer fallback guarantees a free spot if all samples are blocked.
			Vector2 offset = i == 0 ? Vector2.Zero :
				Vector2.FromAngle((float)GD.RandRange(0f, Mathf.Tau)) * (outerRadius + SporeSpacing);
			for (int attempt = 0; i > 0 && attempt < 96; attempt++)
			{
				Vector2 candidate = offsets[GD.RandRange(0, i - 1)] +
					Vector2.FromAngle((float)GD.RandRange(0f, Mathf.Tau)) *
					(float)GD.RandRange(SporeSpacing, SporeSpacing + 4f);
				bool clear = true;
				for (int j = 0; j < i; j++)
					if (candidate.DistanceTo(offsets[j]) < SporeSpacing)
					{
						clear = false;
						break;
					}
				if (clear && candidate.LengthSquared() < offset.LengthSquared())
					offset = candidate;
			}
			offsets[i] = offset;
			outerRadius = Mathf.Max(outerRadius, offset.Length());

			Spore spore = _sporeScene.Instantiate<Spore>();
			// Relative velocities point away from the cluster centre. Pairwise
			// distances grow over time, so siblings never cross or touch.
			spore.Setup(Vector2.Down * SporeDownSpeed + offset * SporeScatterRate);

			Node scene = GetTree().CurrentScene;
			Vector2 spawnPosition = GlobalPosition + offset;
			spore.Position = scene is Node2D parent ? parent.ToLocal(spawnPosition) : spawnPosition;
			scene.AddChild(spore);
		}
	}

	private void SpawnExplosion()
	{
		Explosion explosion = _explosionScene.Instantiate<Explosion>();
		GetTree().CurrentScene.AddChild(explosion);
		explosion.GlobalPosition = GlobalPosition;
		explosion.Scale = Vector2.One * 2.5f;
	}
}
