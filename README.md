# RSS Reader

## セットアップ

### 設定ファイルの準備

1. `myrssreader/appsettings.template.json`を`myrssreader/appsettings.json`にコピーします
2. `appsettings.json`内の以下の値を実際の値に置き換えます：
   - `YOUR_GOOGLE_CLIENT_ID_HERE`: Google OAuth 2.0のクライアントID
   - `YOUR_FIREBASE_API_KEY_HERE`: FirebaseのAPIキー
   - `YOUR_FIREBASE_AUTH_DOMAIN_HERE`: FirebaseのAuth Domain

### 実行方法

```bash
cd myrssreader
dotnet run
```

または、Dockerを使用する場合：

```bash
docker compose up -d --build
```

## 注意事項

- `appsettings.json`には機密情報が含まれるため、Gitにコミットしないでください
- 本番環境では環境変数や Azure Key Vault などを使用して設定を管理することを推奨します
