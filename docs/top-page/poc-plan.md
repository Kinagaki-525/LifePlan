# トップページ改修 PoC 準備・検証計画

- 状態: 準備版（本実装・Azure デプロイ前）
- 作業ブランチ: `poc/top-page-ui`（develop `803288568591d4b4bb9f1901b8c0bf87291e19f1` 起点）
- 設計正本: [要件定義・基本/詳細設計・テスト計画](https://github.com/Kinagaki-525/LifePlan/tree/ce82d419b2d55c480787229d4f9a7eea3031c511/docs/top-page)
- Figma: [TOP_PC_ver.2](https://www.figma.com/design/uULQ3UvpBi1o2x5EIQYiXT/LifePlanApp_UI?node-id=103-819)

## 目的と範囲

本実装の前に既存 ASP.NET Core MVC / Razor / Bootstrap で Figma の主要な視覚意図・レスポンシブ表示・操作を実現可能か検証し、要望元と実画面を確認する。設計正本の要件を変更しない。PoC ブランチを本番へマージせず、採用するコードは独立レビューと通常の実装・テストを経る。

1. 既存版の画面を基準記録として取得する。
2. Hero・機能一覧・FAQ・共通ナビ/フッター等を既存の構成と CSS トークンで検証する。Figma の画像を一枚の画面として使用しない。実素材は利用・公開可否確認後に取得し、未確認の実績・感想・無料範囲は仮の事実として掲載しない。
3. PC 1440px、タブレット 768px、スマホ 390px・320px、576/992px 前後を比較し、長文・文字拡大での見切れ、横溢れ、操作領域、メニューと FAQ のキーボード/タッチ操作を確認する。
4. 共通 CSS の変更後、シミュレーター・記事・問い合わせ・プライバシー等の回帰を確認する。未公開機能の状態を維持する。
5. 夫婦で見た目・操作を確認し、採用・修正・保留を記録。要件に影響する変更は了承後に正本へ反映する。

## 現状と画面の見方

- リポジトリの `infra/resources.bicep` は Linux B1 の本番 Web App 1 個を定義、`cd.yml` は master push と手動実行で本番へデプロイする。Azure 実環境・GitHub environment の保護ルールは未確認。
- B1 はデプロイメントスロット非対応（[Microsoft Learn](https://learn.microsoft.com/azure/app-service/deploy-staging-slots)）。同一 App Service Plan に別 Web App を置くことは可能だが、CPU/メモリ等を共有する（[Microsoft Learn](https://learn.microsoft.com/azure/app-service/overview-hosting-plans)）。既存 SKU のままの追加 Web App は候補であり、リソースの空き・費用・アクセス制御を確認するまで作成しない。
- 当面は Azure に接続しない PoC 専用 GitHub Actions で、実際の Razor アプリを起動して Chromium の画面幅別スクリーンショットと診断 JSON を出力する。Actions の `PoC UI snapshots` の実行結果から `poc-ui-snapshots` を取得する（保存 7 日）。画面画像であり、操作可能な URL や実機検証ではない。
- ローカル実機確認は [既存実機手順](../common/real-device-testing.md) を参照。ただし旧版は環境名のみで本番計測が止まらないため、GTM/FP pixel の出力抑止・実広告クリック防止・実メール不可を確認するまでは通常ブラウザ/実機で開かない。
- スマホから操作できる共有 URL は別の検証用 Web App などを選定し、認証で閲覧者を限定する。初期は既定 HTTPS ホスト名を使い、DNS 変更やプラン変更は行わない方針。既存アプリ/設定を複製しない。本番用 OIDC/資格情報は流用せず、別環境・別のデプロイ権限を対象 Web App にのみ設定する。本番のリソース使用量・費用・権限を確認し、ユーザー承認後に構築する。

## 安全条件

- PoC 専用ワークフローは専用ブランチの push のみを対象とし、Azure ログイン、デプロイ、既存 CI/CD 変更を行わない。既存 CD の手動実行は行わない。
- GitHub リポジトリは公開設定。基準版の取得のみに先行使用する。PoC の未公開素材・コピーやスクリーンショットの公開可否を確認し、非公開情報を commit / Actions artifact に含めない。
- GitHub runner では Staging・発行済みアプリ（本番同様に dotnet publish）・loopback のみで起動し、計測許可は false、広告 URL/pixel は example.invalid を使用。本番資格情報を渡さない。ブラウザはページを開く前に外部リクエストを捕捉し遮断、外部送信を伴う操作や問い合わせ送信を行わない。サーバーは既存トップページの GET だけを対象とし microCMS/SMTP の接続や実メールを試験しない。
- 公開前の本番相当計測テスト、正式文言・画像、実端末、アクセシビリティ、回帰、性能検証は詳細テスト計画に従う。PoC は代替しない。

## PoC 判定

| 観点 | 合格の目安 | 証拠 |
| --- | --- | --- |
| Figma | 主要な構成・トーン・視覚的優先順位の再現 | Figma と画面の比較・要望元レビュー |
| 幅別 | 320～1440px で意図しない横溢れ、切れ、重なりがない | PC 模擬スクリーンショット、寸法、実機 |
| 操作 | 主要導線、メニューと FAQ、フォーカスが機能する。未公開機能は非リンク | 操作結果 |
| 安全 | 実広告・GTM・実メールの通信、公開データ変更なし | ダミー設定・通信/DOM 検証 |
| 既存機能 | 共通部品の変更で回帰を起こさない | 比較とテスト |

準備時点で UI は未改修。PoC の実装、素材取得、Azure 作成、操作可能な共有 URL の発行、実機確認は未実施。
