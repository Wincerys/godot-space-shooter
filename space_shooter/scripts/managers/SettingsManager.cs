using Godot;

// Autoload singleton. Owns the player's settings, applies them to the
// engine, and persists them to disk so they survive a restart.
//
// Volumes are stored 0..1 (linear, matching how a slider feels) and
// converted to decibels only when handed to the AudioServer.
public partial class SettingsManager : Node
{
	private const string SettingsPath = "user://settings.cfg";
	private const string AudioSection = "audio";
	private const string DisplaySection = "display";

	// Below this the slider is treated as fully off, because
	// LinearToDb(0) is negative infinity.
	private const float SilenceThreshold = 0.001f;
	private const float SilenceDb = -80f;
	private const float OutputGain = 0.75f;
	public const float DefaultMasterVolume = 0.5f;
	public const float DefaultMusicVolume = 1f;
	public const float DefaultSfxVolume = 1f;

	public float MasterVolume { get; private set; } = DefaultMasterVolume;
	public float MusicVolume { get; private set; } = DefaultMusicVolume;
	public float SfxVolume { get; private set; } = DefaultSfxVolume;
	public bool Fullscreen { get; private set; } = false;

	public override void _Ready()
	{
		Load();
		ApplyAll();
	}

	public void SetMasterVolume(float value)
	{
		MasterVolume = Mathf.Clamp(value, 0f, 1f);
		ApplyBusVolume("Master", MasterVolume);
	}

	public void SetMusicVolume(float value)
	{
		MusicVolume = Mathf.Clamp(value, 0f, 1f);
		ApplyBusVolume("Music", MusicVolume);
	}

	public void SetSfxVolume(float value)
	{
		SfxVolume = Mathf.Clamp(value, 0f, 1f);
		ApplyBusVolume("SFX", SfxVolume);
	}

	public void SetFullscreen(bool enabled)
	{
		Fullscreen = enabled;
		ApplyFullscreen();
	}

	public void ApplyAll()
	{
		ApplyBusVolume("Master", MasterVolume);
		ApplyBusVolume("Music", MusicVolume);
		ApplyBusVolume("SFX", SfxVolume);
		ApplyFullscreen();
	}

	private static void ApplyBusVolume(string busName, float linear)
	{
		int index = AudioServer.GetBusIndex(busName);

		if (index < 0)
		{
			GD.PushWarning(
				$"SettingsManager: no audio bus named '{busName}'. Check that " +
				"default_bus_layout.tres is in the project root with Master, Music and SFX buses.");
			return;
		}

		// Apply the overall reduction once, after Music and SFX feed into Master.
		float gain = linear * (busName == "Master" ? OutputGain : 1f);
		float db = linear <= SilenceThreshold ? SilenceDb : Mathf.LinearToDb(gain);
		AudioServer.SetBusVolumeDb(index, db);
	}

	private void ApplyFullscreen()
	{
		// GetWindow() is the higher-level equivalent of DisplayServer and
		// works reliably from an autoload; setting Mode directly keeps
		// the SceneTree's own window state in sync.
		Window window = GetWindow();

		if (window == null)
		{
			GD.PushWarning("SettingsManager: no window available -- cannot change fullscreen.");
			return;
		}

		window.Mode = Fullscreen
			? Window.ModeEnum.Fullscreen
			: Window.ModeEnum.Windowed;
	}

	public void Save()
	{
		var config = new ConfigFile();

		config.SetValue(AudioSection, "master", MasterVolume);
		config.SetValue(AudioSection, "music", MusicVolume);
		config.SetValue(AudioSection, "sfx", SfxVolume);
		config.SetValue(DisplaySection, "fullscreen", Fullscreen);

		Error error = config.Save(SettingsPath);

		if (error != Error.Ok)
			GD.PushWarning($"SettingsManager: failed to save settings ({error}).");
	}

	private void Load()
	{
		var config = new ConfigFile();

		if (config.Load(SettingsPath) != Error.Ok)
			return; // No settings file yet -- defaults above stand.

		MasterVolume = (float)config.GetValue(AudioSection, "master", MasterVolume);
		MusicVolume = (float)config.GetValue(AudioSection, "music", MusicVolume);
		SfxVolume = (float)config.GetValue(AudioSection, "sfx", SfxVolume);
		Fullscreen = (bool)config.GetValue(DisplaySection, "fullscreen", Fullscreen);
	}
}
