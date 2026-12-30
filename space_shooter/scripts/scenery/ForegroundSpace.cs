using Godot;

public static class ForegroundSpace
{
	public static bool Touches(ForegroundObstacle wall, Vector2 point, float radius)
	{
		foreach (Node child in wall.GetChildren())
		{
			if (child is not CollisionPolygon2D shape)
				continue;
			Vector2 local = point;
			Vector2[] polygon = shape.Polygon;
			for (int i = 0; i < polygon.Length; i++)
				polygon[i] = shape.ToGlobal(polygon[i]);
			if (Geometry2D.IsPointInPolygon(local, polygon))
				return true;
			for (int i = 0; i < polygon.Length; i++)
				if (local.DistanceTo(Geometry2D.GetClosestPointToSegment(local, polygon[i], polygon[(i + 1) % polygon.Length])) < radius)
					return true;
		}
		return false;
	}

	public static bool PickupIsClear(Node context, Vector2 position)
	{
		foreach (Node node in context.GetTree().GetNodesInGroup("foreground"))
		{
			if (node is not ForegroundObstacle wall || wall.IsQueuedForDeletion())
				continue;
			// Test the icon's footprint and its near-future downward path relative
			// to the scrolling walls. Actual outlines preserve usable side gaps.
			for (int ahead = 0; ahead <= 96; ahead += 24)
				if (Touches(wall, position + Vector2.Down * ahead, 32f))
					return false;
		}
		return true;
	}

	public static Vector2 PlacePickup(Node context, Vector2 wanted)
	{
		wanted.X = Mathf.Clamp(wanted.X, 64f, 896f);
		if (PickupIsClear(context, wanted))
			return wanted;
		float inward = wanted.X < 480f ? 1f : -1f;
		for (float distance = 16f; distance <= 832f; distance += 16f)
		{
			Vector2 candidate = new(Mathf.Clamp(wanted.X + inward * distance, 64f, 896f), wanted.Y);
			if (PickupIsClear(context, candidate))
				return candidate;
		}
		return new Vector2(480f, wanted.Y);
	}
}
