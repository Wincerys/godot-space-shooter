using Godot;

// Between-stage card: fades in, shows a continuously increasing stage
// number, holds, then fades out and reports back.
//
// ProcessMode is Always (set in the scene) so the card can still animate
// if the level manager pauses gameplay underneath it during the swap.
public partial class LevelTransition : CanvasLayer
{
	[Export] public bool ShowCards { get; set; } = true;

	[Signal]
	public delegate void FinishedEventHandler();

	private const float FadeInDuration = 0.375f;
	private const float HoldDuration = 1.05f;
	private const float FadeOutDuration = 0.375f;

	private Control _root;
	private Label _stageNumberLabel;
	private int _stagesPerCycle;

	private Tween _tween;

	public override void _Ready()
	{
		_root = GetNode<Control>("TransitionRoot");
		_stageNumberLabel = GetNode<Label>("TransitionRoot/CenterContainer/VBoxContainer/LevelNumberLabel");

		_root.Modulate = new Color(1, 1, 1, 0);
		_root.Visible = false;

		// Deferred: LevelManager joins the group in its own _Ready, and
		// sibling _Ready order isn't guaranteed. Deferring runs this
		// after every node in the frame has finished initialising.
		CallDeferred(MethodName.ConnectToLevelManager);
	}

	private void ConnectToLevelManager()
	{
		if (GetTree().GetFirstNodeInGroup("level_manager") is not LevelManager manager)
		{
			GD.PushWarning(
				"LevelTransition: no node in group 'level_manager' -- level cards will " +
				"not appear. Is LevelManager in this scene?");
			return;
		}

		manager.LevelStarted += OnLevelStarted;
		_stagesPerCycle = manager.LevelsPerCycle;
	}

	private void OnLevelStarted(int level, int cycle, string levelName)
	{
		if (ShowCards)
			Show((cycle - 1) * _stagesPerCycle + level);

		// The boss spawns its own layered music from Boss._Ready, so
		// don't also start a level track and have the two fight.
		if (levelName == "Boss")
			return;

		GetNodeOrNull<MusicManager>("/root/MusicManager")?.PlayLevelMusic(level);
	}

	public void Show(int stageNumber)
	{
		_stageNumberLabel.Text = $"STAGE {stageNumber}";

		_root.Visible = true;
		_root.Modulate = new Color(1, 1, 1, 0);

		// Kill any in-flight card so rapid level changes don't stack
		// two tweens fighting over the same alpha.
		_tween?.Kill();
		_tween = CreateTween();
		_tween.SetPauseMode(Tween.TweenPauseMode.Process);

		_tween.TweenProperty(_root, "modulate:a", 1f, FadeInDuration);
		_tween.TweenInterval(HoldDuration);
		_tween.TweenProperty(_root, "modulate:a", 0f, FadeOutDuration);

		_tween.TweenCallback(Callable.From(() =>
		{
			_root.Visible = false;
			EmitSignal(SignalName.Finished);
		}));
	}

	// Total on-screen time, if the caller would rather time it manually
	// than await the signal.
	public static float TotalDuration => FadeInDuration + HoldDuration + FadeOutDuration;
}
