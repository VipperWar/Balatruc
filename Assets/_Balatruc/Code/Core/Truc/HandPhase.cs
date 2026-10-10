namespace Balatruc.Core.Truc
{
    /// <summary>
    /// Fases de una mano de Truc.
    /// </summary>
    public enum HandPhase
    {
        Dealing,
        AwaitingAction,
        AwaitingBetResponse,
        ResolvingTrick,
        Scoring,
        Finished
    }
}
