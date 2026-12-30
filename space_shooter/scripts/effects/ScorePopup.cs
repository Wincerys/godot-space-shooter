using Godot;

public partial class ScorePopup : Node2D
{
	private Label _scoreLabel;

	public override void _Ready()
	{
		_scoreLabel = GetNode<Label>("ScoreLabel");
	}

	public void Setup(int points)
	{
		_scoreLabel.Text = $"+{points}";

		Tween tween = CreateTween();
		tween.SetParallel();

		tween.TweenProperty(this, "position:y", Position.Y - 35f, 0.6f);
		tween.TweenProperty(this, "modulate:a", 0f, 0.6f);

		tween.SetParallel(false);
		tween.TweenCallback(Callable.From(QueueFree));
	}
}
