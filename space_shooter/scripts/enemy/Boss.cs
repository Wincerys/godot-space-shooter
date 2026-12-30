using Godot;

public partial class Boss : Enemy
{
	[Export(PropertyHint.Range, "0.1,10,0.1,or_greater")] public float ShotInterval { get; set; } = 1.2f;
	[Export] public int BulletDamage { get; set; } = 10;
	[Export] public float BulletSpeed { get; set; } = 260f;
	[Export] public float WarningDuration { get; set; } = 2.5f;
	[Export] public float ApproachDuration { get; set; } = 2.15f;
	[Export] public float SpreadAngle { get; set; } = 14f;

	private enum Stage { Warning, Approaching, Fighting, Exploding }
	private Stage _stage = Stage.Warning;
	private float _stageTime;
	private int _explosionsSpawned;
	private Vector2 _restPosition;
	private Vector2 _entryPosition;
	private ShaderMaterial _material;
	private Label _label;
	private CollisionPolygon2D _collision;
	private static readonly Vector2[] ExplosionOffsets =
	{
		new(-90, -40), new(85, 35), new(-55, 65),
		new(65, -55), new(0, 10), new(0, 105)
	};

	private PackedScene _bulletScene;
	private PackedScene _explosionScene;
	private Player _player;
	private Marker2D _muzzle;
	private ProgressBar _healthBar;
	private float _shotTimer;

	public override void _Ready()
	{
		base._Ready();
		_bulletScene = ResourceLoader.Load<PackedScene>("res://scenes/projectiles/enemybullet.tscn");
		_explosionScene = ResourceLoader.Load<PackedScene>("res://scenes/effects/explosion.tscn");
		_player = GetTree().GetFirstNodeInGroup("player") as Player;
		_muzzle = GetNode<Marker2D>("Muzzle");
		_healthBar = GetNode<ProgressBar>("BossHUD/HealthBar");
		_healthBar.MaxValue = MaxHealth;
		_healthBar.Value = Health;
		_shotTimer = Mathf.Max(0.1f, ShotInterval);
		_label = GetNode<Label>("BossHUD/Label");
		_collision = GetNode<CollisionPolygon2D>("CollisionPolygon2D");
		_restPosition = Position;
		_entryPosition = new Vector2(Position.X, -160f);
		Position = _entryPosition;
		// The supplied atlas has a magenta background; retain the normal enemy hit flash.
		_material = (ShaderMaterial)GetNode<Sprite2D>("BossSprite").Material;
		_material.SetShaderParameter("remove_magenta", true);
		_material.SetShaderParameter("fade_alpha", 0f);

		// Warning siren fires once as the boss announces itself.
		AudioManager?.PlayBossWarning();

		// Swap the level track for the layered boss stems.
		GetNodeOrNull<MusicManager>("/root/MusicManager")?.PlayBossMusic();
	}

	public override void _Process(double delta)
	{
		_healthBar.Value = Mathf.Max(0, Health);
		if (!IsInstanceValid(_player) || _player.Lives <= 0)
			return;

		_stageTime += (float)delta;
		switch (_stage)
		{
			case Stage.Warning:
				_label.Modulate = new Color(1f, 0.45f, 0.2f, 0.65f + 0.35f * Mathf.Abs(Mathf.Sin(_stageTime * 6f)));
				if (_stageTime >= Mathf.Max(0f, WarningDuration))
				{
					_stage = Stage.Approaching;
					_stageTime = 0f;
					_label.Text = "100% HP";
					_label.Modulate = Colors.White;

					// Siren has been looping through the warning phase.
					AudioManager?.StopBossWarning();
				}
				break;
			case Stage.Approaching:
				float progress = Mathf.Clamp(_stageTime / Mathf.Max(0.1f, ApproachDuration), 0f, 1f);
				Position = _entryPosition.Lerp(_restPosition, Mathf.SmoothStep(0f, 1f, progress));
				_material.SetShaderParameter("fade_alpha", progress);
				if (progress >= 1f)
				{
					_stage = Stage.Fighting;
					_healthBar.Show();
					_collision.SetDeferred(CollisionPolygon2D.PropertyName.Disabled, false);
				}
				break;
			case Stage.Fighting:
				_label.Text = $"{Mathf.CeilToInt(100f * Mathf.Max(0, Health) / MaxHealth)}% HP";
				bool lowHealth = Health <= MaxHealth / 3f;
				_material.SetShaderParameter("damage_tint", lowHealth ? new Color(1f, 0.45f, 0.4f) : Colors.White);
				_label.Modulate = lowHealth ? new Color(1f, 0.3f, 0.2f) : Colors.White;
				break;
			case Stage.Exploding:
				// Keep the boss in the threat group until its short death sequence finishes.
				while (_explosionsSpawned < ExplosionOffsets.Length && _stageTime >= _explosionsSpawned * 0.15f)
				{
					SpawnExplosion(ExplosionOffsets[_explosionsSpawned++], 2f);
					AudioManager?.PlayEnemyExplosion();
				}
				if (_stageTime >= 1f)
				{
					SpawnExplosion(Vector2.Zero, 4f);
					AudioManager?.PlayBossExplosionBig();
					HandleDeath();
					QueueFree();
				}
				break;
		}
	}

	public override void _PhysicsProcess(double delta)
	{
		if (_stage != Stage.Fighting || IsDying || !IsInstanceValid(_player) || _player.Lives <= 0)
			return;

		float interval = Mathf.Max(0.1f, ShotInterval) / (Health <= MaxHealth * 2f / 3f ? 1.5f : 1f);
		if (Health <= MaxHealth / 3f)
			interval /= 1.3f;
		_shotTimer = Mathf.Min(_shotTimer, interval);
		_shotTimer -= (float)delta;
		if (_shotTimer > 0f)
			return;

		FireBullet(0f);
		if (Health <= MaxHealth / 3f)
		{
			FireBullet(-SpreadAngle);
			FireBullet(SpreadAngle);
		}

		// One sound per volley, not per bullet -- otherwise the
		// three-way spread at low health triples the volume.
		AudioManager?.PlayBossShoot();

		_shotTimer = interval;
	}

	private void FireBullet(float angle)
	{
		EnemyBullet bullet = _bulletScene.Instantiate<EnemyBullet>();
		bullet.Damage = BulletDamage;
		bullet.Speed = BulletSpeed;
		bullet.Direction = (_player.GlobalPosition - _muzzle.GlobalPosition).Normalized().Rotated(Mathf.DegToRad(angle));
		Node scene = GetTree().CurrentScene;
		bullet.Position = scene is Node2D parent ? parent.ToLocal(_muzzle.GlobalPosition) : _muzzle.GlobalPosition;
		scene.AddChild(bullet);
	}

	public override void TakeDamage(int damage)
	{
		if (_stage == Stage.Fighting)
			base.TakeDamage(damage);
	}

	protected override void Die()
	{
		_stage = Stage.Exploding;
		_stageTime = 0f;
		_healthBar.Hide();
		_label.Hide();
		_collision.SetDeferred(CollisionPolygon2D.PropertyName.Disabled, true);

		// Safety net -- the siren should already have stopped when the
		// warning phase ended, but make sure it can't outlive the boss.
		AudioManager?.StopBossWarning();
		AudioManager?.PlayBossDefeated();

		GetNodeOrNull<MusicManager>("/root/MusicManager")?.StopBossStems();
	}

	// The boss plays its own layered explosion sequence above, so skip
	// the generic single explosion sound the base class would fire.
	protected override void PlayDeathSound() { }

	private void SpawnExplosion(Vector2 offset, float scale)
	{
		Explosion explosion = _explosionScene.Instantiate<Explosion>();
		GetTree().CurrentScene.AddChild(explosion);
		explosion.GlobalPosition = GlobalPosition + offset;
		explosion.Scale = Vector2.One * scale;
		explosion.ZIndex = ZIndex + 1;
	}
}
