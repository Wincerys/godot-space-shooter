using Godot;
using System.Collections.Generic;
using System.Linq;

// Autoload singleton. Owns all background music.
//
// Level music uses two players and crossfades between them so tracks
// never cut abruptly. Boss music is layered: five stems of identical
// length are started together and a random subset is left audible, so
// each boss fight sounds different while staying perfectly in sync.
public partial class MusicManager : Node
{
	private const string MusicBusName = "Music";
	private const float CrossfadeDuration = 1.5f;
	private const float SilentDb = -80f;

	// Boss layering: how many of the five stems play at once.
	// At least two, so it never sounds thin.
	private const int MinBossStems = 2;

	private AudioStreamPlayer _trackA;
	private AudioStreamPlayer _trackB;
	private AudioStreamPlayer[] _bossStems;

	// Which of the two level players is currently the audible one.
	private bool _usingTrackA = true;
	private AudioStream _levelTrack;
	private int _currentMusicLevel = -1;
	private Tween _stemTween;
	private Tween _fadeTween;

	private readonly RandomNumberGenerator _rng = new();

	// Level music pools. Lighter levels get the three exploration
	// tracks, heavier ones the three action tracks -- one track per
	// level across a cycle. Level 7 is the boss and uses the stems, so
	// it never reaches this mapping.
	private static readonly int[] LighterLevels = { 1, 2, 3 };

	private AudioStream[] _exploTracks;
	private AudioStream[] _actionTracks;

	public override void _Ready()
	{
		_rng.Randomize();

		_trackA = GetNode<AudioStreamPlayer>("TrackA");
		_trackB = GetNode<AudioStreamPlayer>("TrackB");

		_bossStems = new[]
		{
			GetNode<AudioStreamPlayer>("BossIntro"),
			GetNode<AudioStreamPlayer>("BossVerse"),
			GetNode<AudioStreamPlayer>("BossNeuro"),
			GetNode<AudioStreamPlayer>("BossBreakdown"),
			GetNode<AudioStreamPlayer>("BossPiano")
		};

		_exploTracks = LoadTracks("explo_1", "explo_2", "explo_3");
		_actionTracks = LoadTracks("action_1", "action_2", "action_3");

		RouteToMusicBus();
		EnableLooping();

		_trackA.VolumeDb = SilentDb;
		_trackB.VolumeDb = SilentDb;
	}

	private static AudioStream[] LoadTracks(params string[] names)
	{
		var list = new List<AudioStream>();

		foreach (string name in names)
		{
			string path = $"res://assets/audio/music/{name}.ogg";

			if (ResourceLoader.Exists(path))
				list.Add(ResourceLoader.Load<AudioStream>(path));
			else
				GD.PushWarning($"MusicManager: missing music track at {path}.");
		}

		return list.ToArray();
	}

	private void RouteToMusicBus()
	{
		if (AudioServer.GetBusIndex(MusicBusName) < 0)
		{
			GD.PushWarning(
				$"MusicManager: no audio bus named '{MusicBusName}' -- music will play on " +
				"Master and the music volume slider will do nothing.");
			return;
		}

		foreach (Node child in GetChildren())
		{
			if (child is AudioStreamPlayer player)
				player.Bus = MusicBusName;
		}
	}

	// Music must loop; the loop flag lives on the stream resource.
	private void EnableLooping()
	{
		foreach (Node child in GetChildren())
		{
			if (child is AudioStreamPlayer player && player.Stream is AudioStreamOggVorbis ogg)
				ogg.Loop = true;
		}

		foreach (AudioStream stream in _exploTracks.Concat(_actionTracks))
		{
			if (stream is AudioStreamOggVorbis ogg)
				ogg.Loop = true;
		}
	}

	// --- Public API -------------------------------------------------

	public void PlayMenuMusic()
	{
		StopBossStems(false);
		_currentMusicLevel = -1;

		string path = "res://assets/audio/music/menu.ogg";

		if (!ResourceLoader.Exists(path))
		{
			GD.PushWarning($"MusicManager: missing menu music at {path}.");
			return;
		}

		CrossfadeTo(ResourceLoader.Load<AudioStream>(path));
	}

	// Picks a random track from the pool that suits this level.
	public void PlayLevelMusic(int level)
	{
		StopBossStems(false);

		// Already playing this level's track -- don't re-roll and
		// crossfade to a different one. Both the start menu and the
		// level card request music, so this can fire twice per level.
		bool levelTrackPlaying =
			(_trackA.Playing && _trackA.Stream == _levelTrack) ||
			(_trackB.Playing && _trackB.Stream == _levelTrack);

		if (level == _currentMusicLevel && levelTrackPlaying)
			return;

		AudioStream[] pool = LighterLevels.Contains(level) ? _exploTracks : _actionTracks;

		if (pool.Length == 0)
		{
			GD.PushWarning($"MusicManager: no tracks available for level {level}.");
			return;
		}

		_currentMusicLevel = level;
		_levelTrack = pool[_rng.RandiRange(0, pool.Length - 1)];
		CrossfadeTo(_levelTrack);
	}

	// Boss music: a random combination of the five stems, minimum two.
	// All five are started together so they stay sample-aligned, then
	// the unpicked ones are silenced rather than left unplayed.
	public void PlayBossMusic()
	{
		FadeOutLevelMusic();

		int stemCount = _rng.RandiRange(MinBossStems, _bossStems.Length);
		var chosen = new HashSet<int>();

		while (chosen.Count < stemCount)
			chosen.Add(_rng.RandiRange(0, _bossStems.Length - 1));

		for (int i = 0; i < _bossStems.Length; i++)
		{
			AudioStreamPlayer stem = _bossStems[i];

			if (stem.Stream == null)
				continue;

			stem.VolumeDb = chosen.Contains(i) ? 0f : SilentDb;
			stem.Play();
		}

		GD.Print($"MusicManager: boss music using {chosen.Count} of {_bossStems.Length} stems.");
	}

	// Fades the stems out and hands back to whatever level track was
	// playing before the boss. Without the handback the boss death would
	// leave the game silent for the rest of the run.
	public void StopBossStems(bool resumeLevelMusic = true)
	{
		bool anyPlaying = false;

		foreach (AudioStreamPlayer stem in _bossStems)
		{
			if (stem.Playing)
				anyPlaying = true;
		}

		if (!anyPlaying)
		{
			if (resumeLevelMusic)
				ResumeLevelMusic();

			return;
		}

		_stemTween?.Kill();
		_stemTween = CreateTween();
		_stemTween.SetParallel(true);

		foreach (AudioStreamPlayer stem in _bossStems)
		{
			if (stem.Playing)
				_stemTween.TweenProperty(stem, "volume_db", SilentDb, CrossfadeDuration);
		}

		_stemTween.Chain().TweenCallback(Callable.From(() =>
		{
			foreach (AudioStreamPlayer stem in _bossStems)
			{
				if (stem.Playing)
					stem.Stop();
			}

			if (resumeLevelMusic)
				ResumeLevelMusic();
		}));
	}

	// Brings back the level track the boss interrupted. Falls back to
	// picking a fresh one if nothing was recorded (e.g. the boss was the
	// first thing played this session).
	public void ResumeLevelMusic()
	{
		if (_levelTrack != null)
			CrossfadeTo(_levelTrack);
		else
			PlayLevelMusic(1);
	}

	public void StopAll()
	{
		StopBossStems(false);
		FadeOutLevelMusic();
	}

	// --- Internals --------------------------------------------------

	private void CrossfadeTo(AudioStream stream)
	{
		if (stream == null)
			return;

		AudioStreamPlayer outgoing = _usingTrackA ? _trackA : _trackB;
		AudioStreamPlayer incoming = _usingTrackA ? _trackB : _trackA;

		// Already playing this track -- don't restart it.
		if (outgoing.Playing && outgoing.Stream == stream)
			return;

		incoming.Stream = stream;

		if (stream is AudioStreamOggVorbis ogg)
			ogg.Loop = true;

		incoming.VolumeDb = SilentDb;
		incoming.Play();

		_fadeTween?.Kill();
		_fadeTween = CreateTween();
		_fadeTween.SetParallel(true);
		_fadeTween.TweenProperty(incoming, "volume_db", 0f, CrossfadeDuration);
		_fadeTween.TweenProperty(outgoing, "volume_db", SilentDb, CrossfadeDuration);
		_fadeTween.Chain().TweenCallback(Callable.From(() =>
		{
			if (outgoing.Playing)
				outgoing.Stop();
		}));

		_usingTrackA = !_usingTrackA;
	}

	private void FadeOutLevelMusic()
	{
		AudioStreamPlayer current = _usingTrackA ? _trackA : _trackB;

		if (!current.Playing)
			return;

		_fadeTween?.Kill();
		_fadeTween = CreateTween();
		_fadeTween.TweenProperty(current, "volume_db", SilentDb, CrossfadeDuration);
		_fadeTween.TweenCallback(Callable.From(() => current.Stop()));
	}
}