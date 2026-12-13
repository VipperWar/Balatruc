using System;
using System.IO;
using UnityEngine;

namespace Balatruc.Run
{
    /// <summary>
    /// Guarda y carga la expedición en curso (RunState) en JSON, en Application.persistentDataPath/run.json.
    /// Una sola partida. Al guardar se escribe primero un temporal y se conserva la copia anterior (run.json.bak),
    /// así que un cierre a mitad de escritura no deja la partida inservible: al cargar se prueba también la copia.
    /// Lo que no esté en RunState no se guarda (posición exacta del jugador, por ejemplo): al continuar se aparece
    /// en el punto de inicio de la sala actual.
    /// </summary>
    public static class SaveSystem
    {
        /// <summary>Formato del fichero. Si cambia RunState de forma incompatible, se sube y las partidas viejas se rechazan.</summary>
        public const int FormatVersion = 2; // 2: duelos en pasillos, sin salas de combate

        private const string FileName = "run.json";

        [Serializable]
        private sealed class SaveFile
        {
            public int version;
            public string gameVersion;
            public string savedAtUtc;
            public RunState run;
        }

        public static string FilePath => Path.Combine(Application.persistentDataPath, FileName);
        private static string BackupPath => FilePath + ".bak";
        private static string TempPath => FilePath + ".tmp";

        public static bool HasSave => File.Exists(FilePath) || File.Exists(BackupPath);

        /// <summary>Guarda la run. false si no se ha podido escribir (el motivo va a la consola).</summary>
        public static bool Save(RunState run)
        {
            if (run == null || run.currentFloor == null) return false;
            try
            {
                var file = new SaveFile
                {
                    version = FormatVersion,
                    gameVersion = Application.version,
                    savedAtUtc = DateTime.UtcNow.ToString("o"),
                    run = run
                };
                File.WriteAllText(TempPath, JsonUtility.ToJson(file, prettyPrint: true));
                if (File.Exists(FilePath)) File.Copy(FilePath, BackupPath, overwrite: true);
                File.Copy(TempPath, FilePath, overwrite: true);
                File.Delete(TempPath);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError($"[SaveSystem] No se ha podido guardar en {FilePath}: {e.Message}");
                return false;
            }
        }

        /// <summary>Carga la run guardada. Si el fichero principal está dañado, prueba la copia anterior.</summary>
        public static bool TryLoad(out RunState run)
        {
            if (TryRead(FilePath, out run, out string reason)) return true;
            if (File.Exists(FilePath)) Debug.LogWarning($"[SaveSystem] {FilePath}: {reason}. Se prueba la copia anterior.");
            if (TryRead(BackupPath, out run, out string backupReason)) return true;
            if (File.Exists(BackupPath)) Debug.LogWarning($"[SaveSystem] {BackupPath}: {backupReason}.");
            run = null;
            return false;
        }

        /// <summary>Borra la partida (al abandonar o al terminar la run).</summary>
        public static void Delete()
        {
            foreach (var path in new[] { FilePath, BackupPath, TempPath })
            {
                try { if (File.Exists(path)) File.Delete(path); }
                catch (Exception e) { Debug.LogWarning($"[SaveSystem] No se ha podido borrar {path}: {e.Message}"); }
            }
        }

        private static bool TryRead(string path, out RunState run, out string reason)
        {
            run = null;
            if (!File.Exists(path)) { reason = "no existe"; return false; }
            try
            {
                var file = JsonUtility.FromJson<SaveFile>(File.ReadAllText(path));
                if (file == null) { reason = "fichero vacío"; return false; }
                if (file.version != FormatVersion) { reason = $"formato {file.version}, se esperaba {FormatVersion}"; return false; }
                if (!IsConsistent(file.run, out reason)) return false;
                run = file.run;
                return true;
            }
            catch (Exception e)
            {
                reason = e.Message;
                return false;
            }
        }

        /// <summary>Comprobaciones mínimas para no reconstruir un piso roto.</summary>
        private static bool IsConsistent(RunState run, out string reason)
        {
            var floor = run?.currentFloor;
            if (floor == null || floor.rooms == null || floor.rooms.Count == 0) { reason = "sin piso"; return false; }

            int count = floor.rooms.Count;
            for (int i = 0; i < count; i++)
            {
                var room = floor.rooms[i];
                if (room == null || room.id != i) { reason = $"sala {i} mal numerada"; return false; }
                if (room.connections == null) room.connections = new System.Collections.Generic.List<int>();
                foreach (int other in room.connections)
                    if (other < 0 || other >= count) { reason = $"la sala {i} conecta con {other}, que no existe"; return false; }
            }
            if (floor.entranceId < 0 || floor.entranceId >= count || floor.exitId < 0 || floor.exitId >= count)
            { reason = "entrada o salida fuera del piso"; return false; }
            if (run.currentRoomId < 0 || run.currentRoomId >= count) { reason = "sala actual fuera del piso"; return false; }
            if (run.floorCount <= 0 || run.floorIndex < 0 || run.floorIndex >= run.floorCount) { reason = "piso fuera de la run"; return false; }

            // Partidas de antes de los objetos: sin inventario.
            if (run.itemIds == null) run.itemIds = new System.Collections.Generic.List<string>();
            if (run.lostLootIds == null) run.lostLootIds = new System.Collections.Generic.List<string>();
            if (run.activeItemId == null) run.activeItemId = "";
            if (run.companionItemId == null) run.companionItemId = "";
            if (run.duelBoons == null) run.duelBoons = new System.Collections.Generic.List<DuelBoon>();
            if (run.cardPaints == null) run.cardPaints = new System.Collections.Generic.List<Balatruc.Core.Cards.CardPaint>();
            if (run.chickpeas < 0) run.chickpeas = 0;
            if (run.keys < 0) run.keys = 0;

            if (run.currentCorridors == null) run.currentCorridors = new System.Collections.Generic.List<Balatruc.Core.Map.CorridorNode>();
            foreach (var c in run.currentCorridors)
                if (c == null || c.fromId < 0 || c.fromId >= count || c.toId < 0 || c.toId >= count)
                { reason = "pasillo con salas que no existen"; return false; }

            reason = null;
            return true;
        }
    }
}
