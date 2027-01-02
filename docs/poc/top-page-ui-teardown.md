# トップページUI PoC の終了手順

## 運用上の前提
- この環境は UI の事前確認のみ。Azure App Service Free (F1 / Japan West) を使用し、料金が生じる追加サービスやプラン変更は行わない。
- 本番の Web App、App Service plan、リソースグループ、デプロイ資格情報、master/develop は対象外。
- 公開前に認証・許可された閲覧者・HTTPS・PoC 設定・基本発行資格情報無効を確認。認証またはデプロイが失敗した場合、公開ネットワークアクセスを無効に戻す。
- 確認用 URL の利用終了はユーザーの完了判断を待つ。設計・UI 検証結果は保存し、変更履歴を失わない。

## 終了時チェックリスト
1. [ ] GitHub のリポジトリ変数 `POC_DEPLOY_ENABLED` を false にする（設定済みの場合）。実行中の PoC デプロイがないことを確認する。
2. [ ] Azure の PoC Web App `lifeplan-poc-top-ui` の外部アクセスを停止する。
3. [ ] `rg-lifeplan-poc-jpw` 内の全リソース一覧を確認する。PoC の `lifeplan-poc-top-ui` と `asp-lifeplan-poc-free` だけが対象。別用途のリソースがあればグループ単位では削除しない。
4. [ ] 上記 PoC 専用 Web App、F1 プラン、空になった PoC リソースグループを削除する。削除前に対象一覧をユーザーへ提示して確認を得る。
5. [ ] Microsoft Entra の認証用 `lifeplan-poc-top-ui` とデプロイ用 `lifeplan-poc-deploy` の登録および関連サービスプリンシパル／フェデレーション資格情報を削除する（本番用登録は変更しない）。
6. [ ] GitHub の PoC 専用設定 `POC_AZURE_CLIENT_ID`、`POC_AZURE_TENANT_ID`、`POC_AZURE_SUBSCRIPTION_ID`、`POC_DEPLOY_ENABLED` を、実際に存在するものだけ削除する。本番 environment `production` は変更しない。
7. [ ] Azure リソースとアプリ登録の消滅、GitHub 設定の消滅、PoC URL の停止を確認。本番が引き続き動作することは読み取りで確認する。
8. [ ] PoC ブランチ・UI 検証証跡は要件確定・本実装のため保持し、ブランチ削除等は別判断とする。

## 留意事項
F1 のリソース制限に達しても有料 SKU に変更しない。期限を迎えた閲覧用資格情報を更新するのは検証継続が必要な場合のみ。Azure 削除と Entra/GitHub の設定整理は別々に必要である。
