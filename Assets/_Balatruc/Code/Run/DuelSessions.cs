using Balatruc.Data;
using UnityEngine;

namespace Balatruc.Run
{
    /// <summary>
    /// La partida de Truc en curso (IDuelSession), para IItemContext.CurrentDuel. La apunta la mesa de Truc al empezar
    /// y la borra al cerrarse. Fuera de un duelo, Current es null y los acompañantes no se pueden usar.
    /// </summary>
    public static class DuelSessions
    {
        private static IDuelSession current;

        // Enter Play Mode sin domain reload: los estáticos sobreviven entre Play y Play.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => current = null;

        public static IDuelSession Current
        {
            get
            {
                if (current is Object unityObject && unityObject == null) current = null; // destruida sin borrarse
                return current;
            }
        }

        public static void Begin(IDuelSession session) => current = session;

        public static void End(IDuelSession session)
        {
            if (current == session) current = null;
        }
    }
}
