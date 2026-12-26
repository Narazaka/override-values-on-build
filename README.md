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

Targetsの一覧に値を上書きしたいコンポーネントを追加し、設定します。

### コンポーネントを選ぶには？

コンポーネントを個別に設定するには、コンポーネントのヘッダ部分をドラッグ&ドロップする必要があります。

OverrideValuesOnBuildが付いているGameObjectをヒエラルキー上で右クリックして、一番下にある「Properties...」というメニューを選ぶとそのオブジェクトがポップアップ表示になります。

![ContextMenu->Properties...](docs~/properties.png)

このポップアップしたOverrideValuesOnBuildに、対象のコンポーネントのヘッダ部分をドラッグ&ドロップする方法が便利です。

![Drag & Drop](docs~/dandd.png)

### 複数のコンポーネントをまとめて上書きする

Targetsには、コンポーネントやGameObjectをいくつでも追加できます。

- **コンポーネント**を追加すると、そのコンポーネントだけを上書きします。
- **GameObject**を追加すると、その下にあるコンポーネントのうち、「Target Type」で選んだ種類のもの全てを上書きします（非アクティブなものも含みます）。

「Target Type」は、最初に追加したコンポーネントの種類に自動で決まります。GameObjectだけを追加した場合は、プルダウンから選んでください。

一度決まった種類は、選び直さない限り変わりません。違う種類のコンポーネントを追加しても、警告を出してそれだけ上書きしません。

「Show Values Of」では、どのコンポーネントの現在の値を表示するかを選べます。何を選んでも上書きの結果は変わりません。

複数のOverrideValuesOnBuildが同じコンポーネントを上書きする場合は、コンポーネントでの指定がGameObjectでの指定より優先されます。

0.4.0-beta.0までに設定したものは「Target」の欄に表示され、そのまま動作します。「Use Multiple Targets」を押すとTargetsの一覧に移せます（移した後は、古いバージョンでは上書きされなくなります）。

### Prefabに切り出して他のアバターで使う

OverrideValuesOnBuildの付いたGameObjectだけをPrefabにして、他のアバターの中に置いて使うことができます。

アバター内のオブジェクトへの参照（Targetsと、上書きする値に指定したオブジェクト）は、アバタールートからのパス・型・同じパスにある同じ型の中での順番としても自動で記録されます。直接の参照が使えない場合は、この記録を使ってアバター内から対象を探します。

- 対象のオブジェクトは、置いた先のアバターでも同じパスにある必要があります。
- 対象が見つからない場合はインスペクターに表示され、ビルド時は警告を出してその上書きを行いません。

### ユースケース

- Quest対応時にPhysBoneのプロパティを変えたい（[VRC Quest Tools](https://kurotu.github.io/VRCQuestTools/)の`VQT Platform Component Remover`などと併用すると便利）
- [MyAvatarBuildSetting](https://narazaka.booth.pm/items/1327703) で設定ごとにコンポーネントのプロパティを変えたい

## 更新履歴

- 0.4.0-beta.1:
  - 複数のコンポーネントをまとめて上書きできるように（GameObjectを指定して、その下にある同じ種類のコンポーネント全てを上書きすることもできます）
  - 上書きする値が壊れていると、後に続く上書きが全て適用されなくなる問題を修正
  - 対象が見つからないとき、インスペクターに対象の名前を表示するように変更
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
