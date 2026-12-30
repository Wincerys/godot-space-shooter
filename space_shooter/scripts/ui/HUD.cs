using Godot;

public partial class HUD : CanvasLayer
{
	private const string DeathScreenScenePath = "res://UI/death_screen/death_screen.tscn";
	private const string LifeIconPath = "res://assets/24bit/PULife.png";

	private static readonly Vector2 LifeIconSize = new(24, 24);

	// Loaded lazily rather than in a static field: a missing file in a
	// static initialiser throws TypeInitializationException and takes the
	// whole class down before _Ready() runs, which silently kills every
	// part of the HUD at once.
	private Texture2D _lifeIcon;

	private Label _scoreLabel;
	private HBoxContainer _livesContainer;
	private ProgressBar _healthBar;
	private Label _weaponLabel;

	private Player _player;
	private ScoreManager _scoreManager;

	private int _score;
	private int _weaponLevel = 1;
	private bool _deathScreenQueued;

	public override void _Ready()
	{
		// GetNodeOrNull, not GetNode: a wrong path returns null and is
		// reported, instead of throwing and aborting the rest of _Ready.
		_scoreLabel = GetNodeOrNull<Label>("HUDRoot/TopLeft/ScoreLabel");
		_livesContainer = GetNodeOrNull<HBoxContainer>("HUDRoot/TopLeft/LivesContainer");
		_healthBar = GetNodeOrNull<ProgressBar>("HUDRoot/BottomLeft/HealthBar");
		_weaponLabel = GetNodeOrNull<Label>("HUDRoot/BottomRight/WeaponLabel");

		ReportMissingNode(_scoreLabel, "HUDRoot/TopLeft/ScoreLabel");
		ReportMissingNode(_livesContainer, "HUDRoot/TopLeft/LivesContainer");
		ReportMissingNode(_healthBar, "HUDRoot/BottomLeft/HealthBar");
		ReportMissingNode(_weaponLabel, "HUDRoot/BottomRight/WeaponLabel");

		if (ResourceLoader.Exists(LifeIconPath))
			_lifeIcon = ResourceLoader.Load<Texture2D>(LifeIconPath);
		else
			GD.PushWarning($"Hud: life icon not found at {LifeIconPath} -- lives will show as boxes.");

		ConnectToPlayer();
		ConnectToScoreManager();
		RefreshWeapon();
	}

	public override void _ExitTree()
	{
		// The score manager survives scene changes; disconnect this HUD before it is freed.
		if (IsInstanceValid(_scoreManager))
			_scoreManager.ScoreChanged -= OnScoreChanged;

		if (IsInstanceValid(_player))
		{
			_player.HealthChanged -= OnHealthChanged;
			_player.LivesChanged -= OnLivesChanged;
			_player.PlayerDied -= OnPlayerDied;
			if (IsInstanceValid(_player.Weapons))
				_player.Weapons.WeaponLevelChanged -= OnWeaponLevelChanged;
		}
	}

	private void ConnectToPlayer()
	{
		var playersInGroup = GetTree().GetNodesInGroup("player");

		if (playersInGroup.Count == 0)
		{
			GD.PushWarning(
				"Hud: no node in group 'player' found. Health, lives and weapon level " +
				"will not update. Check that Player.cs calls AddToGroup(\"player\") in " +
				"_Ready(), and that the Player node sits ABOVE the HUD node in main.tscn " +
				"(siblings run _Ready in tree order, so a HUD placed first would run " +
				"before the Player has joined the group).");
			return;
		}

		_player = playersInGroup[0] as Player;

		if (_player == null)
		{
			GD.PushWarning("Hud: node in group 'player' is not a Player.");
			return;
		}

		SetHealth(_player.Health, _player.MaxHealth);
		SetLives(_player.Lives);

		_player.HealthChanged += OnHealthChanged;
		_player.LivesChanged += OnLivesChanged;
		_player.PlayerDied += OnPlayerDied;

		if (_player.Weapons != null)
		{
			SetWeaponLevel(_player.Weapons.WeaponLevel);
			_player.Weapons.WeaponLevelChanged += OnWeaponLevelChanged;
		}
		else
		{
			GD.PushWarning("Hud: Player.Weapons is null -- weapon level will not update.");
		}
	}

	private void ConnectToScoreManager()
	{
		_scoreManager = GetNodeOrNull<ScoreManager>("/root/ScoreManager");

		if (_scoreManager == null)
		{
			GD.PushWarning(
				"Hud: no ScoreManager autoload at /root/ScoreManager -- score will not " +
				"update. Check Project Settings > Globals > Autoload.");
			SetScore(0);
			return;
		}

		SetScore(_scoreManager.Score);
		_scoreManager.ScoreChanged += OnScoreChanged;
	}

	public void SetScore(int value)
	{
		_score = value;
		RefreshScore();
	}

	public void SetWeaponLevel(int value)
	{
		_weaponLevel = value;
		RefreshWeapon();
	}

	private void SetHealth(int health, int maxHealth)
	{
		if (_healthBar == null)
			return;

		_healthBar.MaxValue = maxHealth;
		_healthBar.Value = health;
	}

	private void SetLives(int lives)
	{
		if (_livesContainer == null)
			return;

		foreach (Node child in _livesContainer.GetChildren())
			child.QueueFree();

		for (int i = 0; i < lives; i++)
		{
			var icon = new TextureRect
			{
				Texture = _lifeIcon,
				CustomMinimumSize = LifeIconSize,
				ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
				StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered
			};

			_livesContainer.AddChild(icon);
		}
	}

	private void RefreshScore()
	{
		if (_scoreLabel != null)
			_scoreLabel.Text = $"SCORE {_score:D6}";
	}

	private void RefreshWeapon()
	{
		if (_weaponLabel != null)
			_weaponLabel.Text = $"WEAPON LV {_weaponLevel}";
	}

	private static void ReportMissingNode(Node node, string path)
	{
		if (node == null)
			GD.PushWarning($"Hud: could not find '{path}'. Is the HUD node in main.tscn an instance of UI/hud/hud.tscn?");
	}

	private void OnHealthChanged(int health, int maxHealth) => SetHealth(health, maxHealth);
	private void OnLivesChanged(int lives) => SetLives(lives);
	private void OnScoreChanged(int score) => SetScore(score);
	private void OnWeaponLevelChanged(int level) => SetWeaponLevel(level);

	private void OnPlayerDied()
	{
		if (_deathScreenQueued)
			return;

		_deathScreenQueued = true;
		// Damage can arrive inside a physics callback; switch scenes after it finishes.
		GetTree().CallDeferred(SceneTree.MethodName.ChangeSceneToFile, DeathScreenScenePath);
	}
}
