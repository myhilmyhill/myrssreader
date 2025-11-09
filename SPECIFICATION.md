# RSSリーダー仕様書

## 1. プロジェクト概要

### 1.1 目的
C#でRSSフィードを取得・集約・表示できるコンテナベースのRSSリーダーAPIを開発する。Google Cloud Run / Azure Container Appsで動作し、完全無料で運用可能な軽量な設計とする。

### 1.2 対象ユーザー
- RSSフィードを購読・閲覧したい開発者
- コンテナ環境で低コスト運用したいユーザー
- 複数のニュースソースを一元管理したいユーザー

### 1.3 実行環境
- **プラットフォーム**: Google Cloud Run / Azure Container Apps / AWS App Runner
- **実行モデル**: Docker コンテナ、REST API
- **コスト方針**: 完全無料枠内での運用
- **言語**: C# (.NET 8.0 Minimal API)

## 2. 機能要件

### 2.1 フィード取得機能
- **フィード一括取得**: 設定されたすべてのフィードURLから記事を取得
- **個別フィード取得**: 指定したフィードのみを取得
- **非同期並列処理**: 複数フィードを同時に取得して高速化
- **エラーハンドリング**: 取得失敗時も他のフィードは継続処理

### 2.2 記事集約機能
- **記事一覧生成**: すべてのフィードから取得した記事を統合
- **記事ソート**: 公開日時の降順でソート
- **期間フィルタリング**: 
  - デフォルト: 1か月以内の記事のみ取得
  - カスタム期間指定可能（from/to パラメータ）
- **記事フィルタリング**: 
  - キーワード検索
  - 日付範囲指定
  - フィードURL別

### 2.3 設定管理機能
- **フィードURL管理**: 
  - URLリストの読み込み
  - 環境変数から取得（複数の環境変数をサポート）
  - 文字列長制限を回避するため分割可能
- **設定の永続化**: 
  - 環境変数のみ（シンプル・無料）

## 3. 非機能要件

### 3.1 パフォーマンス
- コンテナ起動: 初回リクエスト時
- フィード取得（10件）: 10秒以内
- 並列処理による高速化
- レスポンスサイズの最適化（最新50件程度に制限）

### 3.2 信頼性
- フィード取得エラー時の適切なエラーハンドリング
- 不正なRSSフォーマットへの対応
- ネットワークエラー時のタイムアウト設定
- 部分的な失敗でも成功したフィードは返却

### 3.3 コスト効率
- **完全無料運用**: 
  - Google Cloud Run: 月200万リクエスト無料
  - Azure Container Apps: 月180,000 vCPU秒 + 360,000 GiB秒無料
- **ステートレス設計**: データベース不要
- **環境変数で設定管理**: 外部ストレージ不要
- **実行時間の最適化**: 課金時間を最小化

### 3.4 保守性
- Dockerコンテナによるポータビリティ
- ロギングによる実行追跡
- 依存性注入による疎結合な設計
- ユニットテスト可能な設計

## 4. システムアーキテクチャ

### 4.1 コンテナアーキテクチャ
```
┌─────────────────────────────────┐
│   Cloud Run / Container Apps    │
│                                 │
│  ┌───────────────────────────┐ │
│  │  ASP.NET Core Minimal API │ │
│  │  (HTTP Server)            │ │
│  └───────────┬───────────────┘ │
│              │                  │
│  ┌───────────▼───────────────┐ │
│  │  Application Layer        │ │
│  │  (Services)               │ │
│  └───────────┬───────────────┘ │
│              │                  │
│  ┌───────────▼───────────────┐ │
│  │  Domain Layer             │ │
│  │  (Entities, DTOs)         │ │
│  └───────────────────────────┘ │
└────────────┬────────────────────┘
             │
        ┌────▼──────┐
        │RSS Feed   │
        │Servers    │
        └───────────┘
```

### 4.2 実行フロー
1. **HTTP リクエスト**: クライアントがAPIエンドポイントを呼び出し
2. **設定読み込み**: 環境変数からフィードURLリストを取得
3. **並列取得**: 複数のRSSフィードを非同期で取得
4. **集約・フィルタ**: 記事を統合してソート
5. **レスポンス返却**: JSON 形式で返却
6. **コンテナ停止**: 一定時間アクセスがなければ自動停止（コスト削減）

### 4.2 実行フロー
1. **HTTP トリガー**: API 呼び出しで関数が起動
2. **設定読み込み**: Blob Storage または環境変数からフィードURLリストを取得
3. **並列取得**: 複数のRSSフィードを非同期で取得
4. **集約・フィルタ**: 記事を統合してソート
5. **レスポンス返却**: JSON 形式で返却

### 4.3 主要コンポーネント

#### 4.3.1 ドメインモデル
- **Article**: RSS記事情報（永続化なし）
  - FeedUrl (string)
  - Title (string)
  - Description (string)
  - Link (string)
  - PublishedDate (DateTime)
  - Author (string, optional)
  

#### 4.3.2 サービス層
- **ConfigService**
  - GetFeedUrlsAsync() - 環境変数から取得（FEED_URLS_* パターンを自動検出）
  - MergeFeedUrlsFromMultipleEnvVars() - 複数の環境変数を統合

- **RssFetchService**
  - FetchAllFeedsAsync(List<string> urls) - 並列取得
  - FetchSingleFeedAsync(string url) - 単一フィード取得
  - ParseRssFeedAsync(string xmlContent) - RSS解析

- **ArticleAggregationService**
  - AggregateArticlesAsync(List<string> urls) - 記事集約
  - FilterArticlesAsync(List<Article>, FilterOptions) - フィルタリング
  - FilterByDateRangeAsync(List<Article>, DateTime? from, DateTime? to) - 期間フィルタ（デフォルト: 1か月以内）
  - SortArticlesByDateAsync(List<Article>) - ソート

#### 4.3.3 設定管理（環境変数のみ）

**環境変数（複数分割対応）**
```bash
# フィードURLを複数の環境変数に分割可能（文字列長制限対策）
FEED_URLS_1=https://example.com/rss1,https://example.com/rss2,https://example.com/rss3
FEED_URLS_2=https://another.com/feed1,https://another.com/feed2
FEED_URLS_3=https://more.com/rss

# または単一の環境変数
FEED_URLS=https://example.com/rss1,https://example.com/rss2

# その他の設定
TIMEOUT_SECONDS=30
MAX_ARTICLES_PER_FEED=20
MAX_TOTAL_ARTICLES=100
```

**説明**
- `FEED_URLS_1`, `FEED_URLS_2`, `FEED_URLS_3` ... のように連番で複数指定可能
- アプリケーションは `FEED_URLS_*` パターンの環境変数をすべて読み込んで統合
- 単一の `FEED_URLS` だけでも動作可能
- 環境変数の文字列長制限（通常32KB程度）を回避

## 5. 技術スタック

### 5.1 フレームワーク・ライブラリ
- **.NET**: .NET 8.0
- **言語**: C# 12.0
- **WebAPI**: ASP.NET Core Minimal API
- **RSS解析**: System.ServiceModel.Syndication
- **HTTP クライアント**: HttpClient
- **JSON シリアライズ**: System.Text.Json
- **DI コンテナ**: Microsoft.Extensions.DependencyInjection
- **設定管理**: Microsoft.Extensions.Configuration
- **ロギング**: Microsoft.Extensions.Logging
- **コンテナ**: Docker

### 5.2 プロジェクト構成
```
MyRssReader/
├── MyRssReader.Api/              # ASP.NET Core Minimal API
│   ├── Program.cs                # アプリケーションエントリポイント
│   ├── Endpoints/
│   │   └── ArticleEndpoints.cs   # API エンドポイント定義
│   ├── Services/
│   │   ├── RssFetchService.cs
│   │   ├── ArticleAggregationService.cs
│   │   └── ConfigService.cs
│   ├── Models/
│   │   ├── Article.cs
│   │   └── FilterOptions.cs
│   ├── Dockerfile                # Docker イメージ定義
│   ├── .dockerignore
│   └── appsettings.json
├── MyRssReader.Tests/            # ユニットテスト
└── README.md
```

### 5.3 Docker構成
- **ベースイメージ**: mcr.microsoft.com/dotnet/aspnet:8.0
- **ビルドイメージ**: mcr.microsoft.com/dotnet/sdk:8.0
- **ポート**: 8080 (Cloud Run標準)

## 6. 設定仕様

### 6.1 環境変数
```bash
# 必須: フィードURL（複数の環境変数に分割可能）
FEED_URLS=https://news.example.com/rss,https://tech.example.com/feed

# または複数に分割（文字列長制限対策）
FEED_URLS_1=https://news.example.com/rss,https://tech.example.com/feed
FEED_URLS_2=https://blog.example.com/rss,https://dev.example.com/feed
FEED_URLS_3=https://more.example.com/rss

# オプション
TIMEOUT_SECONDS=30
MAX_ARTICLES_PER_FEED=20
MAX_TOTAL_ARTICLES=100
DEFAULT_DAYS_BACK=30
ASPNETCORE_URLS=http://+:8080
```

### 6.2 appsettings.json（デフォルト値）
```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  },
  "RssFetch": {
    "TimeoutSeconds": 30,
    "MaxArticlesPerFeed": 20,
    "MaxTotalArticles": 100,
    "DefaultDaysBack": 30,
    "UserAgent": "MyRssReader/1.0"
  },
  "AllowedHosts": "*"
}
```

### 6.3 Dockerfile
```dockerfile
# ビルドステージ
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["MyRssReader.Api/MyRssReader.Api.csproj", "MyRssReader.Api/"]
RUN dotnet restore "MyRssReader.Api/MyRssReader.Api.csproj"
COPY . .
WORKDIR "/src/MyRssReader.Api"
RUN dotnet build "MyRssReader.Api.csproj" -c Release -o /app/build
RUN dotnet publish "MyRssReader.Api.csproj" -c Release -o /app/publish

# ランタイムステージ
FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "MyRssReader.Api.dll"]
```

## 7. API仕様

### 7.1 エンドポイント

#### GET /api/articles
すべてのフィードから記事を取得

**クエリパラメータ**
- `limit` (int, optional): 取得する記事数（デフォルト: 50）
- `keyword` (string, optional): キーワード検索
- `from` (DateTime, optional): 開始日時（デフォルト: 1か月前）
- `to` (DateTime, optional): 終了日時（デフォルト: 現在）
- `days` (int, optional): 過去N日間の記事を取得（デフォルト: 30）

**レスポンス形式**
- `articles` (Article[]): 記事オブジェクト配列
- `totalCount` (number): 返却した記事数（`articles.length`）
- `fetchedFeeds` (number): 取得に成功したフィード数
- `failedFeeds` (number): 取得に失敗したフィード数
- `errors` (ErrorItem[]?, optional): 部分的失敗時のみ追加される

Article
- `feedUrl` (string)
- `title` (string)
- `description` (string)
- `link` (string)
- `publishedDate` (string, ISO 8601, UTC 例: `2025-11-03T10:00:00Z`)
- `author` (string?, optional)
 

ErrorItem（部分的失敗時）
- `feedUrl` (string)
- `error` (string)

**レスポンス例**
```json
{
  "articles": [
    {
      "feedUrl": "https://news.example.com/rss",
      "title": "Breaking News: Example",
      "description": "This is an example article...",
      "link": "https://news.example.com/article/123",
      "publishedDate": "2025-11-03T10:00:00Z",
  "author": "John Doe"
    }
  ],
  "totalCount": 42,
  "fetchedFeeds": 3,
  "failedFeeds": 0
}
```

#### GET /api/articles/feed
特定のフィードから記事を取得

**クエリパラメータ**
- `url` (string, required): フィードURL
- `limit` (int, optional): 取得する記事数

**レスポンス形式**
- `/api/articles` と同一の構造（`articles`, `totalCount`, `fetchedFeeds`, `failedFeeds`, `errors?`）。
- ただし `articles` は指定した単一フィード由来のみとなる。

**レスポンス例**
```json
{
  "articles": [
    {
      "feedUrl": "https://news.ycombinator.com/rss",
      "title": "YC Example",
      "description": "An example article from HN",
      "link": "https://news.ycombinator.com/item?id=123456",
      "publishedDate": "2025-11-03T10:00:00Z",
  "author": "hn-user"
    }
  ],
  "totalCount": 1,
  "fetchedFeeds": 1,
  "failedFeeds": 0
}
```

### 7.2 タイマートリガー（オプション）
定期的にフィードを取得してキャッシュ更新（将来拡張用）

## 8. エラーハンドリング

### 8.1 例外種別
- **InvalidRssFormatException**: 無効な RSS フォーマット
- **FeedFetchException**: フィード取得エラー（ネットワーク、タイムアウト）
- **ConfigurationException**: 設定読み込みエラー

### 8.2 エラー処理方針
- すべての例外は適切にログに記録
- 部分的な失敗は許容（一部のフィードが失敗しても他は返却）
- タイムアウト設定による長時間実行の防止
- ユーザーフレンドリーなエラーメッセージを返却

**エラーレスポンス形式（部分的失敗時）**
- 通常のレスポンスに `errors` (ErrorItem[]) が追加される。
- `articles` は成功したフィード分のみを含む。
- `failedFeeds` は1以上となり、`fetchedFeeds` は成功件数を示す。

ErrorItem
- `feedUrl` (string)
- `error` (string)

**エラーレスポンス例**
```json
{
  "articles": [...],
  "errors": [
    {
      "feedUrl": "https://broken.example.com/rss",
      "error": "Timeout after 30 seconds"
    }
  ]
}
```

## 9. コスト見積もり

### 9.1 Google Cloud Run（推奨・完全無料）
- **無料枠**: 
  - 月200万リクエスト
  - 360,000 vCPU秒
  - 360,000 GiB秒
  - 1GiB ネットワーク送信
- **想定使用量**: 
  - 1日100回の呼び出し = 月3,000回
  - 1回あたり5秒実行 = 月15,000秒
- **月額コスト**: **$0（完全無料）**

### 9.2 Azure Container Apps（完全無料）
- **無料枠**: 
  - 月180,000 vCPU秒
  - 360,000 GiB秒
- **想定使用量**: 上記と同様
- **月額コスト**: **$0（完全無料）**

### 9.3 AWS App Runner（ほぼ無料）
- **無料枠**: なし（従量課金のみ）
- **想定コスト**: 月$1-2程度

### 9.4 合計想定コスト
- **月額**: **$0（完全無料）**
- **年額**: **$0（完全無料）**

### 9.5 コスト削減のポイント
- 環境変数のみで完結（外部ストレージ不要）
- 自動スケールダウン（アクセスなければ停止）
- 実行時間の最適化
- 無料枠内での運用

## 10. 今後の拡張性

### 10.1 Phase 2 候補機能
- インメモリキャッシュ（レスポンス高速化）
- 記事の既読/未読管理（ユーザー認証必要、外部DB必要）
- お気に入り機能
- OPML形式のインポート/エクスポート
- Webhook通知（新着記事時）
- Web UI の追加（Blazor WASM / React）
- GraphQL API対応

### 10.2 追加ストレージオプション（有料）
- Supabase（PostgreSQL、無料枠500MB）
- PlanetScale（MySQL、無料枠5GB）
- MongoDB Atlas（無料枠512MB）
- Azure Cosmos DB

### 10.3 デプロイ先の追加オプション
- さくらのクラウド（コンテナレジストリ + Kubernetes）
- Railway（簡単デプロイ）
- Fly.io（グローバル展開）
- Render（無料枠あり）

## 11. デプロイ手順

### 11.1 Google Cloud Run へのデプロイ

**前提条件**
- Google Cloud アカウント（無料枠利用可能）
- gcloud CLI インストール済み

**手順**
```bash
# 1. Dockerイメージのビルド
docker build -t myrssreader .

# 2. Google Container Registry にタグ付け
docker tag myrssreader gcr.io/[PROJECT-ID]/myrssreader

# 3. イメージをプッシュ
docker push gcr.io/[PROJECT-ID]/myrssreader

# 4. Cloud Run にデプロイ
gcloud run deploy myrssreader \
  --image gcr.io/[PROJECT-ID]/myrssreader \
  --platform managed \
  --region asia-northeast1 \
  --allow-unauthenticated \
  --set-env-vars FEED_URLS_1="https://news.ycombinator.com/rss,https://www.reddit.com/r/programming/.rss",FEED_URLS_2="https://github.blog/feed/"
```

### 11.2 Azure Container Apps へのデプロイ

**前提条件**
- Azure アカウント（無料枠利用可能）
- Azure CLI インストール済み

**手順**
```bash
# 1. リソースグループ作成
az group create --name rg-rssreader --location japaneast

# 2. Container Apps 環境作成
az containerapp env create \
  --name rssreader-env \
  --resource-group rg-rssreader \
  --location japaneast

# 3. コンテナアプリのデプロイ
az containerapp create \
  --name myrssreader \
  --resource-group rg-rssreader \
  --environment rssreader-env \
  --image [YOUR-REGISTRY]/myrssreader:latest \
  --target-port 8080 \
  --ingress external \
  --env-vars FEED_URLS_1="https://news.ycombinator.com/rss" FEED_URLS_2="https://dev.to/feed"
```

### 11.3 ローカル実行
```bash
# Docker で実行
docker build -t myrssreader .
docker run -p 8080:8080 \
  -e FEED_URLS_1="https://news.ycombinator.com/rss" \
  -e FEED_URLS_2="https://dev.to/feed" \
  myrssreader

# .NET で直接実行
cd MyRssReader.Api
dotnet run
```

## 12. 開発スケジュール（想定）

### Phase 1: 基盤構築（1週間）
- [ ] ASP.NET Core Minimal API プロジェクトの作成
- [ ] Dockerfile の作成
- [ ] ドメインモデルの実装
- [ ] 設定管理サービスの実装
- [ ] RSS取得サービスの基本実装

### Phase 2: コア機能実装（1-2週間）
- [ ] 記事集約サービスの実装
- [ ] 並列処理の実装
- [ ] フィルタリング機能
- [ ] エラーハンドリング
- [ ] APIエンドポイントの実装

### Phase 3: デプロイ・完成（1週間）
- [ ] Google Cloud Run へのデプロイ
- [ ] Azure Container Apps へのデプロイ（オプション）
- [ ] ユニットテストの作成
- [ ] パフォーマンステスト
- [ ] ドキュメント整備（README、API仕様）

## 13. テスト戦略

### 12.1 ユニットテスト
- 各サービスクラスのテスト
- RSS 解析機能のテスト
- フィルタリングロジックのテスト
- モック使用によるHTTP通信のテスト

### 12.2 統合テスト
- エンドツーエンドのAPI呼び出し
- 実際のRSSフィードを使った取得テスト
- エラーケースの検証

### 12.3 テストカバレッジ目標
- 70% 以上のコードカバレッジ

---

## 付録: 設定例

### A. 環境変数設定（Azure Portal）
```
FEED_URLS=https://news.ycombinator.com/rss,https://www.reddit.com/r/programming/.rss
TIMEOUT_SECONDS=30
MAX_ARTICLES_PER_FEED=20
CONFIG_STORAGE_TYPE=Environment
```

---

## 付録: 使用例

### A. API呼び出し例
```bash
# すべての記事を取得（デフォルト: 過去30日間）
curl https://myrssreader-xxx.run.app/api/articles

# 最新10件のみ取得
curl https://myrssreader-xxx.run.app/api/articles?limit=10

# 過去7日間の記事のみ取得
curl https://myrssreader-xxx.run.app/api/articles?days=7

# 特定期間の記事を取得
curl "https://myrssreader-xxx.run.app/api/articles?from=2025-10-01&to=2025-10-31"

# キーワード検索（過去30日間）
curl https://myrssreader-xxx.run.app/api/articles?keyword=docker

# 過去3日間でキーワード検索
curl https://myrssreader-xxx.run.app/api/articles?keyword=kubernetes&days=3

# 特定フィードから取得
curl "https://myrssreader-xxx.run.app/api/articles/feed?url=https://news.ycombinator.com/rss"
```

### B. 環境変数設定例（Google Cloud Run）
```bash
# パターン1: 単一の環境変数
FEED_URLS=https://news.ycombinator.com/rss,https://www.reddit.com/r/programming/.rss,https://github.blog/feed/

# パターン2: 複数に分割（推奨）
FEED_URLS_1=https://news.ycombinator.com/rss,https://www.reddit.com/r/programming/.rss
FEED_URLS_2=https://github.blog/feed/,https://dev.to/feed
FEED_URLS_3=https://techcrunch.com/feed/

TIMEOUT_SECONDS=30
MAX_ARTICLES_PER_FEED=20
DEFAULT_DAYS_BACK=30
```

### C. 環境変数設定例（Azure Container Apps）
```bash
# 複数の環境変数で分割
FEED_URLS_1=https://news.ycombinator.com/rss,https://dev.to/feed
FEED_URLS_2=https://www.reddit.com/r/programming/.rss

TIMEOUT_SECONDS=30
MAX_ARTICLES_PER_FEED=20
DEFAULT_DAYS_BACK=30
```

### D. 環境変数設定例（さくらのクラウド）
```bash
# 複数分割で文字列制限を回避
FEED_URLS_1=https://example1.com/rss,https://example2.com/rss
FEED_URLS_2=https://example3.com/rss,https://example4.com/rss
FEED_URLS_3=https://example5.com/rss

TIMEOUT_SECONDS=30
DEFAULT_DAYS_BACK=30
```

---

## 変更履歴
- 2025-11-03: 初版作成（Docker/Cloud Run向けに更新、完全無料運用）
