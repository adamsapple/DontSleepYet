# DontSleepYet開発プロジェクト

Windows用のユーティリティツールをVisualStudioで開発している。
開発を手伝ってもらいたい。
C#, .net, WinUI などを利用している。
部分的にWin32も利用している。

## コマンド


### $checkver

現在のバージョンを調査しチャットに表示。versionはDontSleepYet.csprojに記載されている。

### $verup v9.9.9.9

masterリポジトリのリリースバージョンを作成とパッケージの発行を行うコマンド。
以下の手順で作業を進める
1. ブランチをmasterに切り替える
1. developの変更をmasterにマージする
1. コマンドの引数に指定された文字列がv9.9.9.9の形式であれば、そのバージョンで.projを修正。(修正箇所は`Version`と`AssemblyVersion`)不正な文字列ならここで作業を終了。
1. Releaseビルドしてエラーが出ないかを確認する。
1. ここまでで問題が無ければ、チャットでUI操作での動作を依頼しコマンドを終了。


### $publish

1. 配布パッケージを作ってよいかを聞く(Y/n)
1. 返答がYであれば「win10-x64.pubxml」にて発行作業を実行。それ以外ならこのコマンドを終了。
1. ビルドが完了するとpublishディレクトリにビルド結果が格納されている。このディレクトリを`DontSleepYet.v[バージョン].zip` という名前でzipアーカイブを作成。
1. masterリポジトリをコミット(コメントは v[バージョン])
    1. push
1. tagの作成 v[バージョン]
    1. タグもpush
1. githubのreleaseを作成
    1. コメントの冒頭はv[バージョン] released.
    1. その後に自動生成した変更履歴を付ける。
    2. zipを添付
1. GitHub CLI（gh）がインストールされていることを確認する。
2. `gh auth status` で認証状態を確認する。
   認証されていなければ作業を停止し、ユーザーに `gh auth login` を依頼する。
3. master とバージョンタグの push が完了していることを確認する。
4. `DontSleepYet.v[バージョン].zip` が存在することを確認する。
5. ZIP 直下に `DontSleepYet.exe` が存在することを確認する。
6. 同じタグの GitHub Release が存在するか確認する。
7. Release が存在しなければ、以下のコマンドで作成し ZIP を添付する。

   gh release create v[バージョン] "[ZIPの絶対パス]" --verify-tag --title "v[バージョン]" --generate-notes

8. Release が既に存在する場合は、既存アセットを確認する。
   同名アセットが存在する場合は、上書き前にユーザーに確認する。
9. Release の URL と添付ファイル名を確認してチャットに表示する。
10. 失敗した場合は原因と完了済みの作業をチャットに表示する。