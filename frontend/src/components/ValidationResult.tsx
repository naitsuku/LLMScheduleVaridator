import React from 'react';
import { ValidationResponse, ValidationResult as VResult, Issue, AgentType } from '@shared/types';

interface ValidationResultProps {
  response: ValidationResponse;
}

const AGENT_COLORS: Record<AgentType, string> = {
  claude: 'bg-orange-100 text-orange-800 border-orange-300',
  gpt: 'bg-green-100 text-green-800 border-green-300',
  gemini: 'bg-blue-100 text-blue-800 border-blue-300',
  grok: 'bg-purple-100 text-purple-800 border-purple-300',
};

const SEVERITY_COLORS = {
  high: 'bg-red-100 text-red-800',
  medium: 'bg-yellow-100 text-yellow-800',
  low: 'bg-gray-100 text-gray-800',
};

const SEVERITY_LABELS = {
  high: '高',
  medium: '中',
  low: '低',
};

function ScoreBadge({ score }: { score: number }) {
  let colorClass = 'bg-red-500';
  if (score >= 80) colorClass = 'bg-green-500';
  else if (score >= 60) colorClass = 'bg-yellow-500';

  return (
    <div className="flex items-center">
      <div className={`w-16 h-16 rounded-full ${colorClass} flex items-center justify-center text-white font-bold text-xl`}>
        {score}
      </div>
      <span className="ml-2 text-sm text-gray-600">/ 100</span>
    </div>
  );
}

function IssueCard({ issue }: { issue: Issue }) {
  return (
    <div className="border-l-4 border-gray-300 pl-3 py-2">
      <div className="flex items-start gap-2">
        <span className={`text-xs px-2 py-1 rounded ${SEVERITY_COLORS[issue.severity]}`}>
          {SEVERITY_LABELS[issue.severity]}
        </span>
        <span className="text-xs px-2 py-1 rounded bg-gray-100 text-gray-700">
          {issue.category}
        </span>
      </div>
      <p className="mt-2 text-sm text-gray-700">{issue.description}</p>
      {issue.location && (
        <p className="mt-1 text-xs text-gray-500">📍 {issue.location}</p>
      )}
    </div>
  );
}

function AgentResult({ result }: { result: VResult }) {
  return (
    <div className="bg-white rounded-lg shadow-md p-6 border-2 border-gray-100">
      <div className="flex justify-between items-start mb-4">
        <span className={`px-3 py-1 rounded-full text-sm font-medium border ${AGENT_COLORS[result.agent]}`}>
          {result.agent.toUpperCase()}
        </span>
        <ScoreBadge score={result.score} />
      </div>

      {!result.success && (
        <div className="mb-4 p-3 bg-red-50 border border-red-200 rounded text-red-700 text-sm">
          エラー: {result.error}
        </div>
      )}

      {result.success && (
        <>
          <div className="mb-4">
            <h4 className="font-semibold text-gray-800 mb-2">総合分析</h4>
            <p className="text-sm text-gray-700 whitespace-pre-wrap">{result.analysis}</p>
          </div>

          {result.issues.length > 0 && (
            <div className="mb-4">
              <h4 className="font-semibold text-gray-800 mb-2">
                問題点 ({result.issues.length}件)
              </h4>
              <div className="space-y-3">
                {result.issues.map((issue, idx) => (
                  <IssueCard key={idx} issue={issue} />
                ))}
              </div>
            </div>
          )}

          {result.suggestions.length > 0 && (
            <div className="mb-4">
              <h4 className="font-semibold text-gray-800 mb-2">改善提案</h4>
              <ul className="list-disc list-inside space-y-1">
                {result.suggestions.map((suggestion, idx) => (
                  <li key={idx} className="text-sm text-gray-700">{suggestion}</li>
                ))}
              </ul>
            </div>
          )}

          <div className="text-xs text-gray-500 text-right">
            処理時間: {result.processingTime}ms
          </div>
        </>
      )}
    </div>
  );
}

function ConsensusPanel({ response }: { response: ValidationResponse }) {
  if (!response.consensus) return null;

  const { consensus } = response;

  return (
    <div className="bg-gradient-to-r from-blue-50 to-purple-50 rounded-lg shadow-md p-6 border-2 border-blue-200">
      <h3 className="text-xl font-bold text-gray-800 mb-4">🎯 統合分析</h3>

      <div className="mb-4">
        <div className="flex items-center gap-3">
          <span className="text-sm text-gray-600">平均スコア:</span>
          <ScoreBadge score={consensus.averageScore} />
        </div>
      </div>

      {consensus.recommendations.length > 0 && (
        <div className="mb-4">
          <h4 className="font-semibold text-gray-800 mb-2">総合的な推奨事項</h4>
          <ul className="space-y-2">
            {consensus.recommendations.map((rec, idx) => (
              <li key={idx} className="flex items-start gap-2 text-sm text-gray-700">
                <span className="text-blue-600">✓</span>
                <span>{rec}</span>
              </li>
            ))}
          </ul>
        </div>
      )}

      {consensus.commonIssues.length > 0 && (
        <div>
          <h4 className="font-semibold text-gray-800 mb-2">
            複数のAIが指摘した問題 ({consensus.commonIssues.length}件)
          </h4>
          <div className="space-y-3">
            {consensus.commonIssues.map((issue, idx) => (
              <IssueCard key={idx} issue={issue} />
            ))}
          </div>
        </div>
      )}
    </div>
  );
}

export default function ValidationResult({ response }: ValidationResultProps) {
  return (
    <div className="space-y-6">
      <div className="flex justify-between items-center">
        <h2 className="text-2xl font-bold text-gray-800">検証結果</h2>
        <span className="text-sm text-gray-600">
          総処理時間: {response.totalProcessingTime}ms
        </span>
      </div>

      <ConsensusPanel response={response} />

      <div className="grid grid-cols-1 md:grid-cols-2 gap-6">
        {response.results.map((result, idx) => (
          <AgentResult key={idx} result={result} />
        ))}
      </div>
    </div>
  );
}
