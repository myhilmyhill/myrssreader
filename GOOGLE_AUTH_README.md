# RSS Reader - Google OAuth 2.0 認証

Google OAuth 2.0を使用したBearer認証付きRSSリーダー

## セットアップ手順

### 1. Google Cloud Consoleでプロジェクトを作成

1. [Google Cloud Console](https://console.cloud.google.com/)にアクセス
2. 新しいプロジェクトを作成
3. 「APIとサービス」→「OAuth同意画面」で同意画面を設定
   - User Type: 外部
   - アプリ名、サポートメールなどを入力
4. 「認証情報」→「認証情報を作成」→「OAuthクライアントID」
   - アプリケーションの種類: ウェブアプリケーション
   - **承認済みのJavaScript生成元**に以下を追加:
     - `http://localhost:8080`
     - `http://127.0.0.1:8080`
   - **承認済みのリダイレクトURI**は空でOK（Google Identity Servicesでは不要）
5. クライアントIDをコピー

### 2. アプリケーション設定

プロジェクトルートの`.env`ファイルを編集してクライアントIDを設定:

```bash
# プロジェクトルート（compose.yamlと同じディレクトリ）の.envを編集
nano .env
```

`.env`ファイルに追加:
```env
# Google OAuth設定
Authentication__Google__ClientId=YOUR_GOOGLE_CLIENT_ID.apps.googleusercontent.com
```

**注意**: 
- Docker Composeが自動的に`.env`を読み込んで環境変数として渡します
- 環境変数は`appsettings.json`より優先されます
- フロントエンド（auth.html）は`/api/auth/config`エンドポイントから自動的にクライアントIDを取得します

### 3. アプリケーションの実行

Docker Composeで実行:
```bash
docker-compose up --build
```

ブラウザで `http://localhost:8080/auth.html` にアクセス

### 4. Googleアカウントでログイン

Googleアカウントでログインして記事を閲覧

## 実装内容

### バックエンド

- **Program.cs**: JWT Bearer認証の設定
- **AuthEndpoints.cs**: Google ID Token検証エンドポイント
- **ArticleEndpoints.cs**: Bearer認証が必要なAPIエンドポイント

### エンドポイント

#### 認証不要
- `POST /api/auth/google/verify`: Google ID Tokenを検証 (使用していない、参考用)

#### 認証必要 (Bearer Token)
- `GET /api/articles`: すべてのRSSフィードから記事を取得
- `GET /api/articles/feed?url=`: 特定のRSSフィードから記事を取得
- `GET /api/auth/me`: 現在のユーザー情報を取得

### フロントエンド

- **auth.html**: Google OAuth 2.0でログインし、Bearer認証でAPIを呼び出すサンプル

## 使い方

1. `auth.html`で「Googleでログイン」ボタンをクリック
2. Googleアカウントでログイン
3. 「記事を読み込む」ボタンをクリック
4. APIからBearer認証で記事を取得して表示

## API呼び出し例

### cURL
```bash
# Google ID Tokenを取得後
curl -H "Authorization: Bearer YOUR_GOOGLE_ID_TOKEN" http://localhost:5000/api/articles
```

### JavaScript (Fetch API)
```javascript
const response = await fetch('/api/articles', {
    method: 'GET',
    headers: {
        'Authorization': `Bearer ${idToken}`,
        'Content-Type': 'application/json'
    }
});
const data = await response.json();
```

## トラブルシューティング

### Error 401: invalid_client / no registered origin

このエラーが表示される場合は、Google Cloud Consoleで以下を確認してください：

1. [Google Cloud Console](https://console.cloud.google.com/) → 「APIとサービス」→「認証情報」
2. 使用しているOAuthクライアントIDをクリック
3. **承認済みのJavaScript生成元**に以下が追加されているか確認:
   - `http://localhost:8080`
   - `http://127.0.0.1:8080`
4. **承認済みのリダイレクトURI**は空でOK（Google Identity Servicesでは不要）
5. 設定を保存後、**必ず数分待ってから**再度ログインを試してください

**注意**: 
- Google Cloud Consoleでの設定変更は反映に**最大5分**かかることがあります
- ブラウザのキャッシュをクリアしてから再試行してください（Ctrl+Shift+Delete）

## 認証フロー

1. フロントエンドがGoogle OAuth 2.0で認証
2. GoogleからID Token (JWT)を取得
3. APIリクエスト時にAuthorizationヘッダーにBearer Tokenとして含める
4. バックエンドでトークンを検証
5. 有効な場合のみリソースへのアクセスを許可

## セキュリティ注意事項

- 本番環境では必ずHTTPSを使用してください
- クライアントIDは公開情報ですが、秘密鍵は絶対に公開しないでください
- ID Tokenには有効期限があります（通常1時間）
- トークンはセキュアに保存してください
- `.env`ファイルは`.gitignore`に含まれており、Gitにコミットされません

## 環境変数の設定

### Docker Compose
プロジェクトルートの`.env`ファイルに設定。`compose.yaml`が自動的に読み込みます。

```env
# .env（プロジェクトルート）
Authentication__Google__ClientId=YOUR_CLIENT_ID
```

### クラウド環境（Azure, AWS, GCPなど）
環境変数を直接設定します。`.env`ファイルは不要です。

#### Azure App Service
```bash
az webapp config appsettings set --name <app-name> --resource-group <group-name> --settings Authentication__Google__ClientId="YOUR_CLIENT_ID"
```

#### Kubernetes
```yaml
env:
  - name: Authentication__Google__ClientId
    value: "YOUR_CLIENT_ID"
```

### 設定の優先順位
1. 環境変数（Docker Composeやクラウドから設定）← **最優先**
2. `appsettings.json`
