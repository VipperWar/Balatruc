# MapConsole

Prueba del generador de pisos **sin abrir Unity**. Compila el mismo código de `Core/Map` que usa el juego, así que lo
que sale aquí es lo que sale en el juego. Las opciones están al principio de `Program.cs`.

Modelo «solo pasillos de duelo» (punto medio con el GDD 7.1, valores por defecto de `MapGenerationSettings`):

- Sin salas de combate: las que no reciben otro tipo son **salas vacías** `[·]`, de relleno y con poco peso.
- 6 salas en el piso 1 y 7 en el 2, 1 y 2 callejones visibles más una **sala secreta en cada piso**, sin ciclos ni
  regla de adyacencia. Tienda y tesoro siempre, hasta 2 eventos más la secreta.
- Duelos en los pasillos (`CorridorPlanner`): 3 en el piso 1 y 4 en el 2. Uno es obligatorio: el **guardián** (el
  pasillo que entra en la salida) o, en el piso del jefe, un pasillo obligatorio al azar. Otro va siempre en el pasillo
  del **tesoro**. La única sala con duelo es la
  del jefe. Los duelos salen del propio piso, así que la misma semilla da los mismos duelos.
- `--tutorial`: el piso fijo del tutorial, con su duelo en el primer pasillo.
- Semilla de pruebas: **1234** (la del sandbox `Sandbox_Map`, `MapDebugTool`).

## Compilar y ejecutar

Con el SDK de .NET 8 o posterior:

```
cd Tools/MapConsole
dotnet run -- --semilla 42
dotnet run -- --validar 20000
```

Sin SDK, solo con Unity y el runtime de .NET (como en el equipo de Steven):

```
sh Tools/MapConsole/build.sh --semilla 42
sh Tools/MapConsole/build.sh --validar 20000 --pisos 3
sh Tools/MapConsole/build.sh --tutorial
```

`build.sh` usa el compilador de C# de Unity (`Editor/Data/DotNetSdkRoslyn/csc.dll`) y deja el resultado en
`bin/csc/` (ignorado por git, como el resto de `bin/`).
