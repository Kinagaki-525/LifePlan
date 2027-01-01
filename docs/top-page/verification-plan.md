# トップページ改修 詳細テスト計画

- 状態: v0.1（実行前）
- [要件](feature-spec.md) AC-01～13、[基本設計](implementation-plan.md) T-01～13、[詳細設計](detailed-design.md) DD-01～11の検証手順。
- 基準版: develop `803288568591d4b4bb9f1901b8c0bf87291e19f1`。実装開始時に最新developを確認し、実際の比較元を記録。
- 本書のケースは期待結果であり、ビルド・テスト・画像の書出し・ブラウザ/実機確認は未実施。実施結果を別途PRに記録する。

## 1. 実行前の安全条件

- 開発・テスト環境は隔離し、実際の広告/GTM・SMTPに試験通信を発生させない。FP有効ケースのURLは `https://example.invalid/fp?ref=test&x=%2F`、pixelは `https://example.invalid/pixel.gif` を用いる。実広告へのクリック・到達性確認・メールの実送信は禁止。外部リクエストを送信前に遮断できる隔離ブラウザの通信ログを確認する。
- 旧版はGTM/広告ピクセルを無条件に出力する可能性があるため、Development指定だけでは安全にならない。改修前後の比較は両方とも隔離したネットワーク/外部リクエスト遮断済みのブラウザで実行する。広告URLをダミーまたは空に上書きする。
- 通常のローカル起動はDevelopment、`Tracking__Enabled=false`、FP URL/pixelの安全な上書きを明示する。例（検証専用の新しいPowerShellセッション。終了後にセッションを閉じ、恒久設定にしない）:

```powershell
$env:DOTNET_ENVIRONMENT = 'Development'
$env:ASPNETCORE_ENVIRONMENT = 'Development'
$env:Tracking__Enabled = 'false'
$env:AffiliateLinks__FpConsultation__Url = 'https://example.invalid/fp?ref=test&x=%2F'
$env:AffiliateLinks__FpConsultation__TrackingPixelUrl = 'https://example.invalid/pixel.gif'
dotnet run --project LifePlan/LifePlan.csproj --no-launch-profile --urls http://127.0.0.1:5250
```

- テストの入力で環境変数を使う場合は有効/無効に明示上書きし、各ケースの起動時設定を再確認。空の場合は現在の.NET構成で確実に空値を渡したことを確認し、必要ならテスト用設定プロバイダー/隔離環境を用いる。user-secretsや本番設定値をコピーしない。計測を有効にするProduction相当は全外部通信を事前遮断した隔離テストだけに限定し、通常ブラウザ/実機では行わない。
- ブラウザのブロックはサーバーからのmicroCMS/SMTP通信を止めない。記事は既存のテスト用データ/読み取りのみの確認を用い、本番データへ変更を行わない。問い合わせは必須項目不足などで入力検証にとどめる。テスト用データが用意できない確認は未実施理由を記録。既存の実機手順は [real-device-testing.md](../common/real-device-testing.md) に従い、Development/計測無効・外部広告ダミー設定を使用する。

## 2. 自動単体テスト（xUnit）

既存のLifePlan.Testsに追加する。新しいNuGetやブラウザE2E基盤は今回必須にしない。Theory/InlineDataで同じ期待結果のケースをまとめてよい。期待値を本番設定や実装コードの同じ式から計算せず、仕様の固定値を用いる。ケース名とファイルは提案。

### 2.1 AffiliateLinkViewModelFactoryTests（既存拡張、UT-AF）

| ID | 入力・条件 | 期待結果 |
| --- | --- | --- |
| AF-01 | HTTPS正常、クエリ `https://example.invalid/fp?ref=abc&x=%2F&b=1`、正常pixel、両URLの前後空白 | VM非null、Trim後のURL・パラメータ順・エンコード完全一致、HasTrackingPixel=true |
| AF-02 | Url=null、空、空白 | VM=null |
| AF-03 | 相対、//example.invalid/fp、http://example.invalid、javascript:、file:、データURL、https:///host欠落等 | VM=null |
| AF-04 | 内部空白、タブ/改行/制御文字、バックスラッシュ、userinfo付きURL、%ZZなど不正エスケープ | VM=null |
| AF-05 | 正常URL、pixel=null/空白 | VM非null、TrackingPixelUrl=null、HasTrackingPixel=false |
| AF-06 | 正常URL、pixel=HTTP/相対/javascript/形式異常（AF-04同等） | URLは保持、pixel=null、HasTrackingPixel=false |
| AF-07 | 不正URL、pixelだけ正常 | VM=null。表示側にリンク/pixelを渡さない |
| AF-08 | 正常URL、rel未指定・空/空白 | Rel="sponsored nofollow noopener noreferrer" |
| AF-09 | rel="sponsored nofollow noopener noreferrer"、前後空白あり | 既定と同内容、必要トークンを保持 |
| AF-10 | rel="nofollow opener sponsored"、"NoOpEnEr OpEnEr noreferrer nofollow nofollow" など | openerなし、noopenerが1個、既存広告トークン保持、重複なし（大文字小文字を無視して比較） |
| AF-11 | IsSponsored=null / true / false、正常URL | true / true / false |
| AF-12 | 正常なHTTPSエンコード例、uppercase HTTPSスキーム、ポート番号付き絶対URL | 形式を満たす場合、元の表現をTrim以外変えずに返す |

既存4テストは保持し、既存の期待値が変わる場合は理由をPRへ記載。URLライブラリの寛容性によって誤った形式が受理される場合があるため、テストで実際に異常文字列を拒否できることを確認する。

### 2.2 SiteFeatureViewModelFactoryTests（追加、UT-SF）

| ID | 入力・条件 | 期待結果 |
| --- | --- | --- |
| SF-01 | Create(true) / Create(false) | 両方Count=6。ID配列は [life-plan, expense-check, housework, wedding, articles, fp-consultation]。ID重複なし |
| SF-02 | 両FP条件 | index 0,4 がavailable=true、LifePlan/IndexとArticles/Index。Fragment=null |
| SF-03 | 両FP条件 | index 1,2,3 がavailable=false、Controller/Action/Fragment=null |
| SF-04 | FP=true | 最後のIDはfp-consultation、available=true、Home/Index/fragment=fp-consultation |
| SF-05 | FP=false | 同ID、available=false、Controller/Action/Fragment=null |
| SF-06 | FP=true→false→true の連続呼出し | 過去のリスト内容が変わらず、現在のFPだけが切り替わる。他の5機能の状態は不変 |
| SF-07 | 両FP条件 | Title/Description/ImagePathが未設定でない、画像パスは~/images/home/のローカル参照、外部URLを持たない |

画像ファイルの存在はSF-07だけで保証しない。実装Cの静的アセット確認とブラウザの画像ロード検証で保証する。

### 2.3 ExternalTrackingViewModelFactoryTests（追加、UT-TR）

| ID | isProduction | 設定文字列 | 期待 IsEnabled |
| --- | --- | --- | --- |
| TR-01 | true | "true"、"TRUE" | true |
| TR-02 | true | null、""、" "、"false"、"0"、"yes"、"unknown" | false |
| TR-03 | false | "true"、"false"、null、不正値 | false |
| TR-04 | true | " true "（Boolean.TryParseが受理する形式） | true |

Program.csのenvironment/configの読み取りとSingleton登録はソースレビュー＋実起動のT-06で照合する。単体のみでRazorのscript/pixel非出力まで確認済みとは扱わない。

## 3. 実ブラウザの受入・回帰ケース

Chrome等の検証用実ブラウザとレスポンシブ表示、可能ならiOS Safari/Android Chromeの実機。実施環境に既存自動UIテスト基盤がある場合は、状態・リンク・ID・計測DOM等を可能な範囲で自動化する。未導入なら画面/DOMの具体ケースを今回の受入に使用し、独立の検証基盤開発を必須化しない。

| ID | 前提・手順 | 合格条件 | T/AC |
| --- | --- | --- | --- |
| UI-01 | PC1512px、Figma全体と新版を並べ、主要セクションの順序・余白・文字階層・イラスト・CTAを比較 | 主要な視覚意図一致、重要差は了承済み。未確認の実績や画像が本番に含まれない | T-01 / AC-01,05 |
| UI-02 | 320/375/390/768/1024/1512px、追加で575/576、991/992px付近。文字拡大200%の代表幅 | ページ本体が横溢れ・見切れ・描画重複しない。カードの文章/ボタンが読め、FAQ/メニュー利用可能。ページ全体のoverflow hiddenで隠していない | T-02 / AC-02,11 |
| UI-03 | トップ/記事詳細/シミュレーター/問い合わせでヘッダーのロゴ・機能一覧・記事・FPを操作 | 内部ルート・アンカー正しい。#features, #fp-consultation はそれぞれ一意。記事active/aria-current、トップだけCTA | T-03 / AC-03 |
| UI-04 | 320/375/390pxで開閉、Tab/Enter/Space、991/992付近。JS無効で再表示 | aria-controls/aria-expandedが状態と一致、閉時のリンクがフォーカス順にない、開時トップCTA含め全リンク到達。JS無効でも表示。非トップCTAを増やさない | T-02/03 / AC-02,03 |
| UI-05 | 5問をクリック/キーボードで開閉（同時に2問開く）、JS無効、長文折返し | 初期全閉、個別開閉、回答はHTML内、可視焦点。見切れず、文言は承認済み事実と公開機能に一致 | T-03 / AC-05 |
| UI-06 | FP URL 正常/未設定/不正の各設定。カードと全画面footerをDOM確認 | 6順・未公開3件が非リンク、FP可否一致、無効の場合PR/pixelなし。正常のhref/rel/target、IsSponsored=false時PRなし。FPナビは案内ページ内 | T-04/06 / AC-04,06 |
| UI-07 | 全ライフプランCTA/フッターをDOM確認。広告リンクはクリックしない | 正しいLifePlan/Indexルート、data-cta-positionはheader/hero/feature/bottom/footerの5箇所（トップ以外は該当箇所のみ）。記事/FP案内を開始CTAとしてマークしない | T-03/07 / AC-03,06 |
| UI-08 | Development・Staging・Productionフラグfalse/未設定/不正、正常ダミーFP/pixelでHTML確認 | GTM script/noscriptおよびpixelが0個、通信なし。FPカードの可否は設定URL形式のみ。Productionかつtrueの検証はUI-09に限定 | T-06 / AC-06,11 |
| UI-09 | 隔離したProduction+明示true、正常/空/不正pixel、正常/不正広告URL、ページロード前から外部通信遮断 | 既存GTM scriptとnoscript iframeが各1個、正常広告＋正常pixelだけトップでpixel1個、他ページ0個。実通信は全ケース0。JS無効でnoscriptも確認 | T-06 / AC-06,11 |
| UI-10 | 基準版とtitle/description/canonical/OGP/JSON-LD/robots/sitemapの比較 | URL、構造化データの形式・用途等維持。文言は公開機能・FP可否・無料範囲と整合（承認済みのみ）。h1=1、FAQ/Reviewの架空マークアップなし | T-07 / AC-05,07 |
| UI-11 | 実ページの各背景で通常/hover/focus/activeの文字と操作境界の色・focusリング、準備中/PR/告知を計測 | 通常文字4.5:1、大きな文字3:1。フォーカス可視、状態は色だけに依存しない。装飾/ロゴ/無効UI例外を文言に適用しない | T-08 / AC-12 |
| REG-01 | トップ→ライフプラン入力、固定テスト入力を旧版と同じ条件で試算、結果→再試算。エラーとなる入力・タブ移動・値保持 | 同じ計算仕様と結果値、エラーメッセージ、再試算、入力契約を維持。表の年度見出し固定・夫婦年齢・横スクロール、グラフ年度選択・系列色が同じ動作 | T-09 / AC-08,11,12 |
| REG-02 | 記事一覧/カテゴリ/ページング/記事詳細（データ取得できる場合） | 遷移・記事本文・サイドバーCTA・カテゴリ選択維持。入力APIやslug不変、共通UIの可視性向上 | T-09 / AC-08,12 |
| REG-03 | お問い合わせ必須項目なし・同意なしで入力検証、プライバシーへ移動 | 入力とエラー表示・既存リンクが動作、実メール送信なし、本文不変 | T-09 / AC-08,12 |
| REG-04 | PC幅/タッチ端末、iOS/Android実機が利用可能なら縦横、フォーム入力、FAQ/ナビ、スクロール | タッチ時入力部品の16px・自動拡大対策、表の横移動と固定見出し、操作領域が回帰しない。実機結果とPC模擬を区別 | T-10 / AC-02,08,11,12 |
| PERF-01 | 同一ブラウザ/ローカル条件/画面幅・キャッシュ条件で基準版と新版を測る。広告通信なし | 画像転送容量・リクエスト数・CLS/LCP参考値を記録し、Hero即時読込と寸法、下部lazy、画像失敗時のCTAを確認。増加量/劣化理由を説明し、大きな劣化なら画像形式/容量を最適化。未計測は理由記載 | T-13 / AC-01,02,11 |

UI-11で計算上の候補比を実画面の結果と混同しない。UI-02の意図しない横溢れはトップ・共通レイアウトを対象とし、シミュレーター表の意図された横スクロールは例外。カードの画像失敗や長い日本語文言、文字拡大、実機で取れる場合のスクリーンショットを記録する。

## 4. ビルド・コードレビュー・リリース判定

実装ブランチで以下を実行し、単体テスト件数・結果・警告をPRに記載する。

```powershell
dotnet build LifePlan.slnx -m:1
dotnet test LifePlan.slnx -m:1
```

- NuGet等のネットワーク制限由来の警告は結果と分ける。既存テスト・追加単体が全件成功すること。CI（PR→develop）も確認する。CI/CDワークフロー追加は不要。
- DD-02～10の差分が基本設計/詳細設計と整合するか、リポジトリのreview-changes/独立担当を用いて確認する（責務、CSSの作用範囲、重複、URL安全性、外部計測抑止、公開状態、SEO）。重大な要件差はユーザー承認前に実装しない。
- リリース前: OI-01～12の公開条件、アセット、正式コピー、実広告設定の形式互換性、AzureのProduction環境名・Tracking__Enabled=trueの設定反映、既存GTM設定の確認を行う。これら未確認、テスト未実行・失敗、主要導線・表示の不具合が残る場合は本番マージを保留する。実機未確認など残るPC模擬の限界はユーザーに明示し、リリース可否は別途判断する。
- 設計/検証の完了とデプロイは区別する。masterへのマージ・CD起動はユーザーと別途判断。

### 4.1 結果記録テンプレート

| 記録項目 | 確認結果 |
| --- | --- |
| 比較元/対象コミット・ブラウザ/OS・画面幅 | 未実施 |
| UT-AF/SF/TR・既存テスト、build/test/CI | 未実施 |
| UI-01～11、REG-01～04、PERF-01 | 未実施 |
| Figmaとの差異（軽微/重要/了承）と素材検証 | 未実施 |
| リクエスト遮断状態と計測送信ゼロの確認 | 未実施 |
| 端末の実機・模擬、未実施項目/理由 | 未実施 |
| OI、実広告設定互換性、本番計測許可 | 未確認 |
| 独立レビュー指摘と対処 | 未実施 |

改めて、これは実装用の期待値・テスト手順書であり、実績ではない。
