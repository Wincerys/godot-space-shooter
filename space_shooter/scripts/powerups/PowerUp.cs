using Godot;

public partial class PowerUp : Area2D
{
	[Export] public PowerUpType Type { get; set; } = PowerUpType.Score;
	[Export] public float FallSpeed { get; set; } = 120f;

	private const float AnimationFps = 10f;
	private const int ScoreBonus = 5000;
	private const int HealAmount = 30;
	private const float InvulnerabilityDuration = 5f;
	private const float DiveInvulnerabilityDuration = 2f;

	private static readonly PackedScene PopupScene =
		ResourceLoader.Load<PackedScene>("res://scenes/powerups/PowerUpPopup.tscn");

	private AudioManager _audioManager;

	private Sprite2D _sprite;
	private float _frameTimer;
	private int _animationFrames = 1;

	public override void _Ready()
	{
		_sprite = GetNode<Sprite2D>("Sprite2D");
		ConfigureSprite();
		GlobalPosition = ForegroundSpace.PlacePickup(this, GlobalPosition);

		_audioManager = GetNodeOrNull<AudioManager>("/root/AudioManager");

		BodyEntered += OnBodyEntered;
	}

	public override void _PhysicsProcess(double delta)
	{
		Position += Vector2.Down * FallSpeed * (float)delta;
		GlobalPosition = ForegroundSpace.PlacePickup(this, GlobalPosition);
		Animate((float)delta);

		if (Position.Y > 850f)
			QueueFree();
	}

	private void ConfigureSprite()
	{
		// Each type carries its own frame layout: the PU* pickup sheets
		// are 4x2 grids of 32x32, PULife is a single icon, and the Clone
		// and Wingtip pickups reuse the escort art, which has taller
		// frames and its own grid.
		(string Path, int H, int V) art = Type switch
		{
			PowerUpType.Weapon => ("res://assets/24bit/PUWeapon.png", 4, 2),
			PowerUpType.Shield => ("res://assets/24bit/PUShield.png", 4, 2),
			PowerUpType.Life => ("res://assets/24bit/PULife.png", 1, 1),
			PowerUpType.Score => ("res://assets/24bit/PUScore.png", 4, 2),
			PowerUpType.Speed => ("res://assets/24bit/PUSpeed.png", 4, 2),
			PowerUpType.Dive => ("res://assets/24bit/PUDive.png", 4, 2),
			PowerUpType.Invulnerability => ("res://assets/24bit/PUInvuln.png", 4, 2),
			PowerUpType.Laser => ("res://assets/24bit/PULaser.png", 4, 2),
			PowerUpType.Missile => ("res://assets/24bit/PUMissil.png", 4, 2),
			PowerUpType.Clone => ("res://assets/24bit/clone.png", 4, 5),
			PowerUpType.Wingtip => ("res://assets/24bit/Wingtip.png", 4, 3),
			_ => ("res://assets/24bit/PUScore.png", 4, 2)
		};

		_sprite.Texture = ResourceLoader.Load<Texture2D>(art.Path);
		_sprite.Hframes = art.H;
		_sprite.Vframes = art.V;
		_sprite.Frame = 0;

		// Clone and Wingtip sheets end with destruction frames that
		// shouldn't appear on a pickup, so stop before them.
		_animationFrames = Type switch
		{
			PowerUpType.Clone => 16,
			PowerUpType.Wingtip => 8,
			_ => art.H * art.V
		};
	}

	private void Animate(float delta)
	{
		if (_animationFrames <= 1)
			return;

		_frameTimer += delta;
		if (_frameTimer < 1f / AnimationFps)
			return;

		_frameTimer = 0f;
		_sprite.Frame = (_sprite.Frame + 1) % _animationFrames;
	}

	private void OnBodyEntered(Node2D body)
	{
		if (body is not Player player)
			return;

		ApplyEffect(player);

		// Records it in the power index and bumps the run tally that the
		// in-run status panel reads.
		GetNodeOrNull<PowerUpCodex>("/root/PowerUpCodex")?.Report(Type);

		// Each power-up type has its own distinct pickup sound.
		_audioManager?.PlayPowerUp(Type);

		ShowPickupPopup();
		QueueFree();
	}

	private void ShowPickupPopup()
	{
		var (text, color) = GetPopupInfo();

		PowerUpPopup popup = PopupScene.Instantiate<PowerUpPopup>();
		GetTree().CurrentScene.AddChild(popup);
		popup.GlobalPosition = GlobalPosition;
		popup.Setup(text, color);
	}

	private (string Text, Color Color) GetPopupInfo()
	{
		return Type switch
		{
			PowerUpType.Weapon => ("WEAPON UP!", new Color(0.4f, 0.8f, 1f)),
			PowerUpType.Shield => ("SHIELD +30", new Color(0.4f, 1f, 0.6f)),
			PowerUpType.Life => ("EXTRA LIFE!", new Color(1f, 0.3f, 0.5f)),
			PowerUpType.Score => ("+5000", new Color(1f, 0.9f, 0.3f)),
			PowerUpType.Speed => ("SPEED UP!", new Color(0.6f, 1f, 0.4f)),
			PowerUpType.Dive => ("DIVE!", new Color(0.8f, 0.6f, 1f)),
			PowerUpType.Invulnerability => ("INVULNERABLE!", new Color(1f, 1f, 0.5f)),
			PowerUpType.Laser => ("LASER UP!", new Color(1f, 0.5f, 0.2f)),
			PowerUpType.Missile => ("MISSILES!", new Color(1f, 0.6f, 0.6f)),
			PowerUpType.Clone => ("CLONE!", new Color(0.7f, 0.85f, 1f)),
			PowerUpType.Wingtip => ("WINGTIPS!", new Color(1f, 0.75f, 0.4f)),
			_ => ("POWER UP", Colors.White)
		};
	}

	private void ApplyEffect(Player player)
	{
		switch (Type)
		{
			// Permanent, nerfed-per-stack upgrades:
			case PowerUpType.Weapon:
				player.UpgradeWeapon();
				break;

			case PowerUpType.Speed:
				player.ApplySpeedBoost();
				break;

			case PowerUpType.Laser:
				player.UpgradeLaser();
				break;

			case PowerUpType.Missile:
				player.UnlockMissiles();
				break;

			case PowerUpType.Clone:
				player.AddCloneDrone();
				break;

			case PowerUpType.Wingtip:
				player.AddWingtips();
				break;

			// One-shot instant effects:
			case PowerUpType.Life:
				player.AddLife();
				break;

			case PowerUpType.Shield:
				player.Heal(HealAmount);
				break;

			case PowerUpType.Score:
				player.GetNodeOrNull<ScoreManager>("/root/ScoreManager")?.AddScore(ScoreBonus);
				break;

			// Temporary defensive tools -- deliberately NOT permanent,
			// since permanent invulnerability would trivialize the game.
			case PowerUpType.Invulnerability:
				player.ActivateInvulnerability(InvulnerabilityDuration);
				break;

			case PowerUpType.Dive:
				player.Dash(DiveInvulnerabilityDuration);
				break;
		}
	}
}