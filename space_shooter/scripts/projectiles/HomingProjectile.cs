using Godot;

// Homer's death projectile. Its name follows the source asset; it flies
// straight at constant speed rather than seeking the player.
public partial class HomingProjectile : EnemyBullet
{
	public override void _Ready()
	{
		// Share normal enemy-shot damage, collision handling and threat tracking.
		base._Ready();
		Sprite2D sprite = GetNode<Sprite2D>("BulletSprite");
		// Positive angles run clockwise. The artwork faces opposite the original
		// heading mapping, so offset by four frames to point away from the burst.
		sprite.Frame = Mathf.PosMod(Mathf.RoundToInt(Direction.Angle() / (Mathf.Pi / 4f)) + 4, 8);
	}

	public override void _PhysicsProcess(double delta)
	{
		Position += Direction * Speed * (float)delta;
		// Keep the selected directional frame, with no drag or timed expiry.
		// A 16 px margin lets the whole sprite leave before removing it.
		if (!GetViewportRect().Grow(16f).HasPoint(GlobalPosition))
			QueueFree();
	}
}
