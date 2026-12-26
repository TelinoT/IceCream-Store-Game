using UnityEngine;

// The little picture in front of a task
[System.Serializable]
public class TaskIcon
{
    public TaskGoalType goal;
    public Sprite sprite;
    public Color color = Color.white;
}
