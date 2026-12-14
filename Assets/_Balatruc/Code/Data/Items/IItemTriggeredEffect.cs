namespace Balatruc.Data
{
    /// <summary>
    /// Efecto que actúa cuando pasa algo en la expedición (RunEvent), mientras se lleva el objeto: el activo, el
    /// acompañante o un pasivo. Es lo que permite pasivos que duran toda la expedición (Hucha de cerdito al salir de
    /// cada piso, «+1 de ventaja en cada duelo»...). Los instantáneos no lo reciben, porque no se llevan.
    /// Un efecto puede ser a la vez IItemEffect (al conseguirlo o usarlo) e IItemTriggeredEffect.
    /// </summary>
    public interface IItemTriggeredEffect
    {
        void OnRunEvent(IItemContext context, RunEvent runEvent);
    }
}
