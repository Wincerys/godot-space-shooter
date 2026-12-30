using Godot;

public partial class Enemy : Area2D
{
	[Export] public int MaxHealth { get; set; } = 1;
	[Export] public int Points { get; set; } = 5000;
	[Export] public int ContactDamage { get; set; } = 20;

	protected bool IsDying { get; private set; }

	// Whether this enemy counts as a boss -- bosses get a much higher
	// chance to drop a Life.
	[Export] public bool IsBoss { get; set; } = false;

	// Chance (0-1) to drop a non-Life power-up on death.
	[Export] public float PowerUpDropChance { get; set; } = 0.06f;

	// Chance (0-1) to drop a Life specifically -- checked separately and
	// first, so Life stays rare and never competes with/is replaced by a
	// regular power-up roll on the same kill. Deliberately much rarer
	// than a regular power-up drop.
	[Export] public float LifeDropChance { get; set; } = 0.005f;

	[Export] public float BossLifeDropChance { get; set; } = 0.5f;

	// Some enemy types (asteroids) shouldn't drop Life at all -- set to
	// false on those subclasses. Regular power-up drops are unaffected.
	[Export] public bool CanDropLife { get; set; } = true;

	private static readonly PowerUpType[] DropTypes =
	{
		PowerUpType.Weapon,
		PowerUpType.Shield,
		PowerUpType.Score,
		PowerUpType.Speed,
		PowerUpType.Dive,
		PowerUpType.Invulnerability,
		PowerUpType.Laser,
		PowerUpType.Missile,
		PowerUpType.Clone,
		PowerUpType.Wingtip
	};

	private int _health;
	protected int Health => _health;

	private ScoreManager _scoreManager;
	private PackedScene _scorePopupScene;
	private PackedScene _powerUpScene;

	protected AudioManager AudioManager;

	private CanvasItem _enemyVisual;
	private ShaderMaterial _flashMaterial;

	public override void _Ready()
	{
		AddToGroup(LevelManager.ThreatGroup);
		// Configure size/grade first in subclasses, then scale once on spawn.
		// Existing enemies keep their health when the stage advances.
		if (GetTree().GetFirstNodeInGroup("level_manager") is LevelManager manager)
			MaxHealth = Mathf.Max(1, Mathf.RoundToInt(MaxHealth * manager.HealthScale));
		_health = MaxHealth;

		_scoreManager = GetNode<ScoreManager>("/root/ScoreManager");

		_scorePopupScene = ResourceLoader.Load<PackedScene>(
            "res://scenes/effects/scorepopup.tscn"
		);

		_powerUpScene = ResourceLoader.Load<PackedScene>(
            "res://scenes/powerups/PowerUp.tscn"
		);

		AudioManager = GetNodeOrNull<AudioManager>("/root/AudioManager");

		SetupHitFlash();

		AreaEntered += OnAreaEntered;
		BodyEntered += OnBodyEntered;
	}

	// Hit flash
	private void SetupHitFlash()
	{
		foreach (Node child in GetChildren())
		{
			if (child is AnimatedSprite2D || child is Sprite2D)
			{
				_enemyVisual = child as CanvasItem;
				break;
			}
		}

		if (_enemyVisual == null)
			return;

		Shader shader = ResourceLoader.Load<Shader>(
            "res://shaders/HitFlash.gdshader"
		);

		_flashMaterial = new ShaderMaterial();
		_flashMaterial.Shader = shader;

		_enemyVisual.Material = _flashMaterial;
	}

	private async void FlashWhite()
	{
		if (_flashMaterial == null)
			return;

		_flashMaterial.SetShaderParameter("flash_amount", 0.35f);

		await ToSignal(
			GetTree().CreateTimer(0.08f),
			SceneTreeTimer.SignalName.Timeout
		);

		if (GodotObject.IsInstanceValid(_enemyVisual))
			_flashMaterial.SetShaderParameter("flash_amount", 0f);
	}

	// Damage
	public virtual void TakeDamage(int damage)
	{
		if (damage <= 0 || IsDying || IsQueuedForDeletion())
			return;

		_health -= damage;

		FlashWhite();
		AudioManager?.PlayEnemyHit();

		if (_health <= 0)
		{
			IsDying = true;
			SetPhysicsProcess(false);
			// Death may split asteroids or spawn pickups; wait until physics queries finish.
			Callable.From(Die).CallDeferred();
		}
	}

	// Bullet collision
	private void OnAreaEntered(Area2D area)
	{
		if (!IsDying && area is Bullet bullet && !bullet.IsQueuedForDeletion())
		{
			bullet.QueueFree();
			TakeDamage(bullet.Damage);
		}
	}

	private void OnBodyEntered(Node2D body)
	{
		if (!IsDying && body is Player player)
			player.TakeDamageFrom(ContactDamage, GlobalPosition);
	}

	// Death
	protected virtual void Die()
	{
		HandleDeath();
		QueueFree();
	}

	// Score + power-up drop -- call this (instead of AwardPoints alone)
	// from every subclass's Die() override.
	protected void HandleDeath()
	{
		AwardPoints();
		TryDropPowerUp();
		PlayDeathSound();
	}

	// Overridable so special enemies (Boss) that play their own layered
	// death sounds can skip the generic explosion sound here.
	protected virtual void PlayDeathSound() => AudioManager?.PlayEnemyExplosion();

	// Score
	protected void AwardPoints()
	{
		_scoreManager.AddScore(Points);

		ScorePopup popup = _scorePopupScene.Instantiate<ScorePopup>();

		GetTree().CurrentScene.AddChild(popup);
		popup.GlobalPosition = GlobalPosition;
		popup.Setup(Points);
	}

	// Power-up drop -- mostly from kills, deliberately rare on the
	// passive field spawner. Life is checked first and separately so it
	// stays rare and doesn't get crowded out by a regular power-up roll.
	private void TryDropPowerUp()
	{
		if (CanDropLife)
		{
			float lifeChance = IsBoss ? BossLifeDropChance : LifeDropChance;

			if (GD.RandRange(0.0, 1.0) <= lifeChance)
			{
				SpawnPowerUp(PowerUpType.Life);
				return;
			}
		}

		if (GD.RandRange(0.0, 1.0) <= PowerUpDropChance)
		{
			SpawnPowerUp(DropTypes[(int)GD.RandRange(0, DropTypes.Length - 1)]);
		}
	}

	private void SpawnPowerUp(PowerUpType type)
	{
		PowerUp powerUp = _powerUpScene.Instantiate<PowerUp>();
		powerUp.Type = type;

		Node scene = GetTree().CurrentScene;
		powerUp.Position = scene is Node2D parent ? parent.ToLocal(GlobalPosition) : GlobalPosition;
		scene.AddChild(powerUp);
	}
}
