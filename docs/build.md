# EventTimeKeeper のビルド

[動作確認・ビルド環境](manual.md#environment)を参照し、Beat Saber に BSIPA と BSML を導入してください。次のコマンドはリポジトリのルートで実行します。

## Release ビルドとテスト

既定の参照先は `%USERPROFILE%\BSManager\BSInstances\1.40.8` です。

```powershell
dotnet build .\EventTimeKeeper.sln -c Release
dotnet run --project .\Tests\Checks.csproj -c Release
```

別の場所にある Beat Saber を使う場合は、`$game` に `Beat Saber.exe` のあるフォルダを指定します。

```powershell
$game = 'D:\Games\Beat Saber'
dotnet build .\EventTimeKeeper.sln -c Release "/p:BeatSaberDir=$game"
dotnet build .\Tests\Checks.csproj -c Release "/p:BeatSaberDir=$game"
dotnet .\Tests\bin\Release\netcoreapp3.1\Checks.dll
```

ビルドした `dist\EventTimeKeeper.dll` をゲームの `Plugins` にコピーします。音声は配布 ZIP の `UserData\EventTimeKeeper` から導入します。既存の音声を差し替えている場合は同名ファイルの上書きに注意してください。

[README に戻る](../README.md)
