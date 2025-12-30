# LLM Schedule Validator

複数のLLMエージェント（Claude, GPT, Gemini, Grok）を使用してスケジュールテキストを多角的に検証するWebアプリケーション。

## 特徴

- **多角的検証**: 4つの異なるLLMエージェントで同時に検証
- **統合分析**: 複数のAIが指摘した共通問題を自動抽出
- **リアルタイム処理**: 並列実行による高速な検証
- **直感的UI**: React + TailwindCSSによるモダンなインターフェース

## 検証項目

各エージェントが以下の観点でスケジュールを分析:

1. **時間の整合性**: 重複や矛盾、非現実的な時間配分
2. **実現可能性**: 移動時間、タスク切り替え、休憩時間
3. **優先度と効率**: タスクの優先順位、最適な順序
4. **リスク管理**: 予期せぬ問題への対応余地

## アーキテクチャ

```
┌─────────────────┐
│  Frontend       │  React + Vite + TypeScript
│  (Port 3000)    │  TailwindCSS
└────────┬────────┘
         │
         │ HTTP/REST
         │
┌────────▼────────┐
│  Backend        │  Node.js + Express + TypeScript
│  (Port 3001)    │
└────────┬────────┘
         │
    ┌────┴────┬────────┬────────┐
    ▼         ▼        ▼        ▼
┌────────┐┌────────┐┌────────┐┌────────┐
│Claude  ││  GPT   ││ Gemini ││  Grok  │
└────────┘└────────┘└────────┘└────────┘
```

## セットアップ

### 前提条件

- Node.js 18以上
- npm または yarn
- 各LLMサービスのAPIキー（最低1つ以上）

### インストール

1. リポジトリのクローン:
```bash
git clone <repository-url>
cd LLMScheduleVaridator
```

2. 環境変数の設定:
```bash
cp .env.example .env
```

`.env`ファイルを編集してAPIキーを設定してください。

3. バックエンドのセットアップ:
```bash
cd backend
npm install
```

4. フロントエンドのセットアップ:
```bash
cd ../frontend
npm install
```

## 起動方法

### 開発環境

2つのターミナルを開いて以下を実行:

**ターミナル1 (バックエンド):**
```bash
cd backend
npm run dev
```

**ターミナル2 (フロントエンド):**
```bash
cd frontend
npm run dev
```

アプリケーションは以下のURLで起動します:
- フロントエンド: http://localhost:3000
- バックエンドAPI: http://localhost:3001

### 本番環境

1. バックエンドのビルド:
```bash
cd backend
npm run build
npm start
```

2. フロントエンドのビルド:
```bash
cd frontend
npm run build
npm run preview
```

## 使い方

1. **エージェント選択**: 使用したいLLMエージェントを選択（複数選択可）
2. **スケジュール入力**: テキストエリアにスケジュールを貼り付け
3. **検証開始**: ボタンをクリックして検証を実行
4. **結果確認**:
   - 各エージェントの詳細な分析結果
   - 複数AIの統合分析
   - 共通して指摘された問題点
   - 改善提案

## API エンドポイント

### GET `/api/health`
サーバーのヘルスチェック

### GET `/api/agents`
利用可能なエージェントのリストを取得

### POST `/api/validate`
スケジュールの検証を実行

リクエストボディ:
```json
{
  "text": "スケジュールテキスト",
  "selectedAgents": ["claude", "gpt", "gemini", "grok"],
  "validationMode": "standard"
}
```

## プロジェクト構成

```
LLMScheduleVaridator/
├── backend/              # バックエンド (Node.js + Express)
│   ├── src/
│   │   ├── agents/      # LLMエージェント実装
│   │   ├── services/    # ビジネスロジック
│   │   ├── routes/      # APIルート
│   │   └── server.ts    # エントリポイント
│   └── package.json
│
├── frontend/            # フロントエンド (React + Vite)
│   ├── src/
│   │   ├── components/  # UIコンポーネント
│   │   ├── api/        # APIクライアント
│   │   └── App.tsx     # メインアプリ
│   └── package.json
│
├── shared/             # 共通型定義
│   └── types.ts
│
├── .env.example        # 環境変数テンプレート
└── README.md
```

## 技術スタック

**フロントエンド:**
- React 18
- TypeScript
- Vite
- TailwindCSS

**バックエンド:**
- Node.js
- Express
- TypeScript
- LLM SDKs:
  - @anthropic-ai/sdk (Claude)
  - openai (GPT)
  - @google/generative-ai (Gemini)
  - openai with custom base URL (Grok)

## トラブルシューティング

### エージェントが表示されない
- `.env`ファイルにAPIキーが正しく設定されているか確認
- バックエンドサーバーが正常に起動しているか確認

### 検証エラーが発生する
- APIキーの有効性を確認
- レート制限に達していないか確認
- ネットワーク接続を確認

### 型エラーが発生する
```bash
npm run type-check
```
で型チェックを実行し、エラーを確認してください。

## ライセンス

MIT

## 貢献

プルリクエストを歓迎します。大きな変更の場合は、まずissueを開いて変更内容を議論してください。
