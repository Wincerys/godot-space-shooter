using Godot;

// Autoload singleton. Every gameplay/menu script that needs to make a
// sound calls one of these Play* methods instead of holding its own
// AudioStreamPlayer -- keeps every sound trigger in one place.
//
// PlaySafe() no-ops silently if a Stream hasn't been assigned, so the
// game runs fine even with slots left empty.
public partial class AudioManager : Node
{
	private const string SfxBusName = "SFX";

	// UI
	private AudioStreamPlayer _menuHover;
	private AudioStreamPlayer _menuSelect;

	// Player
	private AudioStreamPlayer _playerShoot;
	private AudioStreamPlayer _playerHit;
	private AudioStreamPlayer _playerDeath;
	private AudioStreamPlayer _playerRespawn;
	private AudioStreamPlayer _playerDash;

	// Enemies (generic)
	private AudioStreamPlayer _enemyHit;
	private AudioStreamPlayer _enemyExplosion;

	// Boss
	private AudioStreamPlayer _bossWarning;
	private AudioStreamPlayer _bossShoot;
	private AudioStreamPlayer _bossExplosionBig;
	private AudioStreamPlayer _bossDefeated;

	// Meta / game flow
	private AudioStreamPlayer _highScoreAchieved;
	private AudioStreamPlayer _gameOver;

	public override void _Ready()
	{
		_menuHover = GetNode<AudioStreamPlayer>("MenuHover");
		_menuSelect = GetNode<AudioStreamPlayer>("MenuSelect");

		_playerShoot = GetNode<AudioStreamPlayer>("PlayerShoot");
		_playerHit = GetNode<AudioStreamPlayer>("PlayerHit");
		_playerDeath = GetNode<AudioStreamPlayer>("PlayerDeath");
		_playerRespawn = GetNode<AudioStreamPlayer>("PlayerRespawn");
		_playerDash = GetNode<AudioStreamPlayer>("PlayerDash");

		_enemyHit = GetNode<AudioStreamPlayer>("EnemyHit");
		_enemyExplosion = GetNode<AudioStreamPlayer>("EnemyExplosion");

		_bossWarning = GetNode<AudioStreamPlayer>("BossWarning");
		_bossShoot = GetNode<AudioStreamPlayer>("BossShoot");
		_bossExplosionBig = GetNode<AudioStreamPlayer>("BossExplosionBig");
		_bossDefeated = GetNode<AudioStreamPlayer>("BossDefeated");

		_highScoreAchieved = GetNode<AudioStreamPlayer>("HighScoreAchieved");
		_gameOver = GetNode<AudioStreamPlayer>("GameOver");

		RouteAllToSfxBus();
	}

	// Every player here is a sound effect, so route them all to the SFX
	// bus in code. Doing it here rather than relying on each node's Bus
	// property in the scene means the SFX volume slider always works,
	// even if a node was added without its bus set.
	private void RouteAllToSfxBus()
	{
		if (AudioServer.GetBusIndex(SfxBusName) < 0)
		{
			GD.PushWarning(
				$"AudioManager: no audio bus named '{SfxBusName}' -- sound effects will " +
				"play on Master and the SFX volume slider will do nothing. Check that " +
				"default_bus_layout.tres sits next to project.godot in the project root.");
			return;
		}

		foreach (Node child in GetChildren())
		{
			if (child is AudioStreamPlayer player)
				player.Bus = SfxBusName;
		}
	}

	private static void PlaySafe(AudioStreamPlayer player)
	{
		if (player != null && player.Stream != null)
			player.Play();
	}

	public void PlayMenuHover() => PlaySafe(_menuHover);
	public void PlayMenuSelect() => PlaySafe(_menuSelect);

	public void PlayPlayerShoot() => PlaySafe(_playerShoot);
	public void PlayPlayerHit() => PlaySafe(_playerHit);
	public void PlayPlayerDeath() => PlaySafe(_playerDeath);
	public void PlayPlayerRespawn() => PlaySafe(_playerRespawn);
	public void PlayPlayerDash() => PlaySafe(_playerDash);

	public void PlayEnemyHit() => PlaySafe(_enemyHit);
	public void PlayEnemyExplosion() => PlaySafe(_enemyExplosion);

	// The warning is a siren: it loops for as long as the boss is in its
	// warning phase, rather than playing once. Boss.cs calls
	// StopBossWarning() when that phase ends.
	public void PlayBossWarning()
	{
		if (_bossWarning == null || _bossWarning.Stream == null)
			return;

		// Looping is a property of the stream resource, not the player,
		// and differs by format -- set it for whichever we were given.
		switch (_bossWarning.Stream)
		{
			case AudioStreamOggVorbis ogg:
				ogg.Loop = true;
				break;
			case AudioStreamMP3 mp3:
				mp3.Loop = true;
				break;
			case AudioStreamWav wav:
				wav.LoopMode = AudioStreamWav.LoopModeEnum.Forward;
				wav.LoopEnd = (int)(wav.Data.Length / (wav.Stereo ? 4 : 2));
				break;
		}

		_bossWarning.Play();
	}

	public void StopBossWarning()
	{
		if (_bossWarning != null && _bossWarning.Playing)
			_bossWarning.Stop();
	}

	public void PlayBossShoot() => PlaySafe(_bossShoot);
	public void PlayBossExplosionBig() => PlaySafe(_bossExplosionBig);
	public void PlayBossDefeated() => PlaySafe(_bossDefeated);

	public void PlayHighScoreAchieved() => PlaySafe(_highScoreAchieved);
	public void PlayGameOver() => PlaySafe(_gameOver);

	// Each power-up type has its own sound, held on a child node named
	// "PowerUp" + the enum value (e.g. PowerUpShield, PowerUpLaser).
	// Looked up by name so adding a new PowerUpType only needs a matching
	// node in AudioManager.tscn -- no change to this script.
	public void PlayPowerUp(PowerUpType type)
	{
		var player = GetNodeOrNull<AudioStreamPlayer>($"PowerUp{type}");

		if (player == null)
		{
			GD.PushWarning($"AudioManager: no AudioStreamPlayer named 'PowerUp{type}'.");
			return;
		}

		PlaySafe(player);
	}
}