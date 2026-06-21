namespace Platformer.Core
{
    /// <summary>High-level game flow states. UI panels and control gating key off this.</summary>
    public enum GameState
    {
        Boot,
        MainMenu,
        Playing,
        Paused,
        GameOver,
    }
}
