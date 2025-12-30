import React from 'react';
import { AgentType } from '@shared/types';

interface AgentSelectorProps {
  availableAgents: AgentType[];
  selectedAgents: AgentType[];
  onSelectionChange: (agents: AgentType[]) => void;
}

const AGENT_LABELS: Record<AgentType, string> = {
  claude: 'Claude (Anthropic)',
  gpt: 'GPT (OpenAI)',
  gemini: 'Gemini (Google)',
  grok: 'Grok (xAI)',
};

export default function AgentSelector({
  availableAgents,
  selectedAgents,
  onSelectionChange,
}: AgentSelectorProps) {
  const handleToggle = (agent: AgentType) => {
    if (selectedAgents.includes(agent)) {
      onSelectionChange(selectedAgents.filter(a => a !== agent));
    } else {
      onSelectionChange([...selectedAgents, agent]);
    }
  };

  const handleSelectAll = () => {
    onSelectionChange(availableAgents);
  };

  const handleDeselectAll = () => {
    onSelectionChange([]);
  };

  return (
    <div className="bg-white rounded-lg shadow p-6">
      <div className="flex justify-between items-center mb-4">
        <h2 className="text-xl font-semibold text-gray-800">検証エージェント選択</h2>
        <div className="space-x-2">
          <button
            onClick={handleSelectAll}
            className="text-sm text-blue-600 hover:text-blue-800"
          >
            すべて選択
          </button>
          <button
            onClick={handleDeselectAll}
            className="text-sm text-gray-600 hover:text-gray-800"
          >
            すべて解除
          </button>
        </div>
      </div>

      <div className="grid grid-cols-2 md:grid-cols-4 gap-3">
        {availableAgents.map(agent => (
          <label
            key={agent}
            className={`flex items-center p-3 border-2 rounded-lg cursor-pointer transition-all ${
              selectedAgents.includes(agent)
                ? 'border-blue-500 bg-blue-50'
                : 'border-gray-200 hover:border-gray-300'
            }`}
          >
            <input
              type="checkbox"
              checked={selectedAgents.includes(agent)}
              onChange={() => handleToggle(agent)}
              className="mr-2 h-4 w-4 text-blue-600 rounded focus:ring-blue-500"
            />
            <span className="text-sm font-medium text-gray-700">
              {AGENT_LABELS[agent]}
            </span>
          </label>
        ))}
      </div>

      {availableAgents.length === 0 && (
        <div className="text-center py-4 text-gray-500">
          利用可能なエージェントがありません。APIキーを設定してください。
        </div>
      )}
    </div>
  );
}
