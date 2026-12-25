# Override Values on Build

NDMFビルド時にコンポーネントの値を書き換えるOverrideValuesOnBuildコンポーネント

OverrideValuesOnBuildコンポーネントはActiveな場合にのみ上書きを実行します。

![usage](docs~/usage.png)

## Install

### VCC用インストーラーunitypackageによる方法（おすすめ）

https://github.com/Narazaka/override-values-on-build/releases/latest から `net.narazaka.vrchat.override-values-on-build-installer.zip` をダウンロードして解凍し、対象のプロジェクトにインポートする。

### VCCによる方法

1. https://vpm.narazaka.net/ から「Add to VCC」ボタンを押してリポジトリをVCCにインストールします。
2. VCCでSettings→Packages→Installed Repositoriesの一覧中で「Narazaka VPM Listing」にチェックが付いていることを確認します。
3. アバタープロジェクトの「Manage Project」から「Oveerride Values on Build」をインストールします。

## 使い方

アバター内の任意のオブジェクトに「Add Component」ボタンから「OverrideValuesOnBuild」コンポーネントを付けます。

Targetの欄に値を上書きしたいコンポーネントを指定し、設定します。

### コンポーネントを選ぶには？

コンポーネントを個別に設定するには、コンポーネントのヘッダ部分をドラッグ&ドロップする必要があります。

OverrideValuesOnBuildが付いているGameObjectをヒエラルキー上で右クリックして、一番下にある「Properties...」というメニューを選ぶとそのオブジェクトがポップアップ表示になります。

![ContextMenu->Properties...](docs~/properties.png)

このポップアップしたOverrideValuesOnBuildに、対象のコンポーネントのヘッダ部分をドラッグ&ドロップする方法が便利です。

![Drag & Drop](docs~/dandd.png)

### Prefabに切り出して他のアバターで使う

OverrideValuesOnBuildの付いたGameObjectだけをPrefabにして、他のアバターの中に置いて使うことができます。

アバター内のオブジェクトへの参照（Targetと、上書きする値に指定したオブジェクト）は、アバタールートからのパス・型・同じパスにある同じ型の中での順番としても自動で記録されます（Target Reference）。直接の参照が使えない場合は、この記録を使ってアバター内から対象を探します。

- 対象のオブジェクトは、置いた先のアバターでも同じパスにある必要があります。
- 対象が見つからない場合はインスペクターに表示され、ビルド時は警告を出してその上書きを行いません。

### ユースケース

- Quest対応時にPhysBoneのプロパティを変えたい（[VRC Quest Tools](https://kurotu.github.io/VRCQuestTools/)の`VQT Platform Component Remover`などと併用すると便利）
- [MyAvatarBuildSetting](https://narazaka.booth.pm/items/1327703) で設定ごとにコンポーネントのプロパティを変えたい

## 更新履歴

- 0.4.0-beta.0:
  - Prefabに切り出して他のアバターで使えるように（既存のコンポーネントにもパスが記録されるため、シーンやPrefabが変更ありになります）
  - WindowsでAndroid向けにビルドしたとき、VRCQuestToolsのPlatform GameObject/Component RemoverのPC側の設定が使われていた問題を修正
  - VRCQuestToolsのPlatform Component Removerに未登録だとビルドがエラーになる問題を修正
  - アバター外のオブジェクトを書き換えてしまうことがある問題を修正
  - 存在しないプロパティの上書きがあるとビルドがエラーになる問題を修正
  - NDMFの最低バージョンを1.2.0に変更
- 0.3.1:
  - VRChat SDKでアップロード出来なかった問題を修正
  - valueを手で書き換えて無効な文字列になった場合にインスペクターがエラーになっていた問題を修正
- 0.3.0: VRCQuestToolsのPlatform GameObject/Component Removerがあっても常に適用されていた問題を修正
- 0.2.1: changelogUrl等を追加
- 0.2.0: シーン上のオブジェクトをサポート
- 0.1.4: バージョン指定ミス修正
- 0.1.3: バージョン指定修正
- 0.1.2: バージョン指定ミス修正
- 0.1.1: BeforePlugin指定で互換性向上
- 0.1.0: リリース

## License

[Zlib License](LICENSE.txt)
