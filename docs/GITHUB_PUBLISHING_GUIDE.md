# GitHub公開手順

この手順では、ソースコードを公開リポジトリへ登録し、一般利用者向けのインストーラーとPortable版をGitHub Releasesへ登録します。リポジトリへ上げるものとReleaseへ上げるものを混ぜないでください。

## 1. 公開前に使うフォルダ

完成した公開ファイルは次にあります。

```text
artifacts/release/v0.4.2-alpha.1/
```

ソース登録には`MagicRestorer-Source-v0.4.2-alpha.1.zip`を展開した中身を使います。インストーラーとPortable ZIPは、リポジトリの通常ファイルではなくReleaseのAssetsへ添付します。

## 2. GitHubリポジトリを作成

1. GitHubへログインします。
2. 右上の`+`から`New repository`を選びます。
3. Repository nameを`MagicRestorer`などにします。
4. Descriptionへ日本語・英語の短い説明を入力します。
5. `Public`を選択します。
6. 公開用ソースには既にREADME、MIT LICENSE、`.gitignore`があるため、GitHub側のREADME、`.gitignore`、License自動追加は選択しません。
7. `Create repository`を押します。

## 3. ソースコードを登録

ブラウザーだけで登録する場合:

1. `MagicRestorer-Source-v0.4.2-alpha.1.zip`を任意の空フォルダへ展開します。
2. 新しいリポジトリ画面の`uploading an existing file`、または`Add file`→`Upload files`を開きます。
3. ZIPそのものではなく、展開した最上位フォルダ内のファイルとフォルダをアップロードします。
4. Commit messageへ`Initial public alpha source`などと入力します。
5. `Commit changes`を押します。

ファイル数の制限やブラウザーのタイムアウトが起きる場合はGitHub Desktopを使用します。その場合も、`artifacts`、`bin`、`obj`、外部ツールの実行ファイルやAIモデルを通常のGit履歴へ追加しないでください。

## 4. リポジトリ設定

1. `Settings`→`General`→`Features`で`Issues`を有効にします。
2. 必要に応じて`Discussions`も有効にします。
3. `Settings`→`Code security and analysis`でPrivate vulnerability reportingを有効にできる場合は有効にします。
4. リポジトリ上部の説明、Webサイト、Topicsへ`video-upscaling`、`real-esrgan`、`rife`、`windows`、`vulkan`などを設定します。
5. README、LICENSE、PRIVACY、SECURITY、THIRD_PARTY_NOTICESが表示できることを確認します。

## 5. α版Releaseを作成

1. リポジトリ右側の`Releases`から`Create a new release`を開きます。
2. `Choose a tag`へ`v0.4.2-alpha.1`と入力し、新しいタグとして作成します。
3. Release titleを`Magic Restorer α v0.4.2-alpha.1`にします。
4. `Set as a pre-release`を必ず有効にします。
5. `RELEASE_NOTES.md`の内容を説明欄へ貼り付けます。
6. Assetsへ次のファイルを添付します。

```text
MagicRestorer-Setup-v0.4.2-alpha.1-win-x64.exe
MagicRestorer-Portable-v0.4.2-alpha.1-win-x64.zip
MagicRestorer-Source-v0.4.2-alpha.1.zip
SHA256SUMS.txt
release-manifest.json
```

7. `Publish release`を押します。

## 6. 公開後の確認

1. ログアウト状態またはシークレットウィンドウでリポジトリとReleaseを開けることを確認します。
2. インストーラーを1回ダウンロードし、`SHA256SUMS.txt`とハッシュが一致することを確認します。
3. Releaseページに「α版」「未署名」「FFmpegは別途必要」「中間PNG用の大容量一時保存先が必要」と表示されていることを確認します。
4. インストーラーとPortable ZIPのダウンロード数はReleaseの各Assetで確認できます。
5. ReadMeにレビュー先またはIssuesのURLを追加する場合は、実際のリポジトリURLが確定してから更新します。

## 公開してはいけないもの

- ユーザー動画、完成動画、中間PNG、ログ
- `%LOCALAPPDATA%\MagicRestorer`の設定やジョブmanifest
- APIキー、アクセストークン、GitHub認証情報
- `D:\Tools`等の開発PC固有フォルダ
- FFmpeg / FFprobeバイナリ（今回の公開方針では別配布）
- `artifacts/release/publish`の展開済みフォルダを通常のGit履歴へ丸ごと登録すること

## 更新版を公開するとき

1. バージョン番号とリリースノートを更新します。
2. `scripts/Build-PublicRelease.ps1`を実行します。
3. 自動テスト、隔離インストール、アンインストール、ハッシュを確認します。
4. 新しいタグとpre-releaseを作成し、新しいAssetを添付します。
5. 古いReleaseのファイルを差し替えず、新しいReleaseとして履歴を残します。
