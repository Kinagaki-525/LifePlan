# LifePlan

- サービス: 「ふたりの家計」の Web アプリ
- 技術スタック: ASP.NET Core MVC、Razor Views
- 主な提供機能:
  - ライフプランシミュレーター: 家族構成、収入、支出、ライフイベントをもとに将来のキャッシュフローと貯蓄推移を確認
  - 記事表示: microCMS から取得した記事を表示

## ディレクトリ構成

- `LifePlan/`: アプリケーション本体
- `LifePlan.Tests/`: 自動テスト
- `docs/`: 機能仕様・実装方針・開発ガイドの正本
- `specs/`: Spec Kit の機能単位の作業成果物
- `infra/`: Azure インフラ・運用手順

## 開発を始める前に

- [AGENTS.md](AGENTS.md): 人間・AI エージェント共通の作業ルールと参照先
- [共通ガイドライン](.github/copilot-introduction.md): 責務分離、命名、実装・テスト方針
- [AI 駆動開発の標準ワークフロー](docs/ai-development/workflow.md): Codex・Claude Code による実装、検証、PR、独立レビュー
- [ドキュメント索引](docs/index.md): 機能ごとの仕様・実装方針・共通ガイド

## 開発時の確認

- 前提: 既存の .NET SDK とローカル設定が用意されている環境
- 作業ルールに従ってビルド・テストを実行する。

```sh
dotnet build LifePlan.slnx -m:1
dotnet test LifePlan.slnx -m:1
```

- [実機での動作確認手順](docs/common/real-device-testing.md)
- [インフラ・デプロイ手順](infra/README.md)
- 環境構築・ローカル起動の詳細手順は今後の開発基盤整備で補足する。
