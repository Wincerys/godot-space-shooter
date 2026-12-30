using Godot;

public partial class PowerUpPopup : Node2D
{
	private const float RiseDistance = 40f;
	private const float Duration = 1f;

	private Label _label;

	public override void _Ready()
	{
		_label = GetNode<Label>("Label");
	}

	public void Setup(string text, Color color)
	{
		_label.Text = text;
		_label.Modulate = color;

		Tween tween = CreateTween();
		tween.SetParallel(true);
		tween.TweenProperty(this, "position:y", Position.Y - RiseDistance, Duration);
		tween.TweenProperty(_label, "modulate:a", 0f, Duration);
		tween.Finished += QueueFree;
	}
}