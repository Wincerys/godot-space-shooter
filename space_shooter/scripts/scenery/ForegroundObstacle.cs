using Godot;

// Scrolling, indestructible cover. Blocks the ship without contact damage.
public partial class ForegroundObstacle : Area2D
{
	public bool IsSideWall { get; set; } = true;

	public override void _Ready()
	{
		AddToGroup("foreground");
		CollisionLayer = 32;
		CollisionMask = 2 | 8;
		AreaEntered += OnAreaEntered;
		// Keep the area for projectile detection and the source outlines for
		// pickup clearance / wall patrols. A solid body stops player movement.
		var solid = new StaticBody2D { Name = "PlayerBlocker", CollisionLayer = 32, CollisionMask = 0 };
		foreach (Node child in GetChildren())
			if (child is CollisionPolygon2D outline)
				solid.AddChild(new CollisionPolygon2D { Polygon = outline.Polygon, Transform = outline.Transform });
		AddChild(solid);
	}

	private void OnAreaEntered(Area2D area)
	{
		if (!area.IsQueuedForDeletion() && (area is Bullet || area is EnemyBullet))
		{
			area.SetPhysicsProcess(false);
			area.QueueFree();
		}
	}
}
