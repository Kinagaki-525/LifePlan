# AGENTS.md

このリポジトリで人間と AI エージェントが作業する際の入口です。

## Language

- 回答・説明は日本語を優先する。

## Source of Truth

- 作業ルールと責務分離は `.github/copilot-introduction.md` を優先する。
- 開発手順・変更規模の判断・PR の完了条件は `docs/ai-development/workflow.md` を参照する。
- 仕様駆動開発の手順は `docs/ai-development/spec-kit.md` と `.specify/memory/constitution.md`、変更レビューの手順は `docs/ai-development/review-agents.md` を参照する。必要なスキルだけを利用する。
- ライフプランシミュレーターの要件仕様は `docs/simulator/index.md` を正とする。
- ライフプランシミュレーターの実装方針・PR分割は `docs/simulator/implementation-plan.md` を参照する。
- 記事表示機能の要件仕様・実装方針は `docs/articles/` 配下を参照する。
- `specs/` は Spec Kit の機能単位の作業成果物であり、`docs/` の正本に従う。要件の変更は了承を得て `docs/` に反映する（`.specify/memory/constitution.md`、`docs/ai-development/spec-kit.md`）。

## Conflict Resolution

- 各ドキュメントに矛盾がある場合は、実装前に関連箇所を確認する。
- 優先順位だけで安全に判断できる軽微な差分は、以下の順で判断する。
  1. `.github/copilot-introduction.md`
  2. 対象機能の仕様書（例：`docs/simulator/index.md`, `docs/articles/feature-spec.md`）
  3. 対象機能の実装方針（例：`docs/simulator/implementation-plan.md`, `docs/articles/implementation-plan.md`）
- 仕様・責務・画面挙動・データ構造に影響する矛盾がある場合は、実装前にユーザーへ質問する。
- 判断に迷う場合も、推測で進めずユーザーへ確認する。

## Working Rules

- 変更前に既存コードと関連ファイルを確認する。
- 必要最小限の変更で目的を達成する。
- 不要な大規模リファクタは行わない。
- 関係のないファイルへ変更を広げない。
- 破壊的操作は明示的な依頼がない限り行わない。
- 既存の命名規則、コードスタイル、ディレクトリ構成を尊重する。
- ガイドライン・仕様書への追記や新規依存、影響範囲が広い変更は、既存ルールと憲章に従い事前に内容を示してユーザーの了承を得る。
- 実装前に変更の目的・対象外・受入条件を整理する。仕様変更や影響が大きい変更は、合意した仕様・設計・タスクに基づいて実装する。
- 特別な指示がない限り作業ブランチから `develop` への PR を作成する。`develop` / `master` への直接 push、保護ルールの迂回、無断マージ・本番デプロイはしない。

## Verification

- 変更後は可能なら `dotnet build LifePlan.slnx -m:1` を実行する。
- 計算ロジックやテストに関わる変更後は可能なら `dotnet test LifePlan.slnx -m:1` を実行する。
- NuGet 脆弱性データ取得警告など、ネットワーク制限由来の警告が出た場合は、ビルド・テスト結果と分けて報告する。
- PR の受入条件とテスト・確認結果を対応付ける。CI の結果、実行できなかった検証とその理由を明記し、未実行を成功として扱わない。
- 仕様変更・重要ロジック・セキュリティ等は独立した読み取り専用レビューを行い、指摘の修正後は必要な再検証を行う。担当を起動できなければ、その旨を報告する。
