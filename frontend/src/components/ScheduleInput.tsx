import React from 'react';

interface ScheduleInputProps {
  value: string;
  onChange: (value: string) => void;
  onValidate: () => void;
  isValidating: boolean;
  disabled?: boolean;
}

export default function ScheduleInput({
  value,
  onChange,
  onValidate,
  isValidating,
  disabled = false,
}: ScheduleInputProps) {
  const exampleSchedule = `9:00-10:00 チーム会議
10:00-12:00 新機能の設計書作成
12:00-13:00 ランチ休憩
13:00-15:00 コードレビュー
15:00-17:00 実装作業
17:00-18:00 進捗報告書作成`;

  const handleExampleClick = () => {
    onChange(exampleSchedule);
  };

  return (
    <div className="bg-white rounded-lg shadow p-6">
      <div className="flex justify-between items-center mb-4">
        <h2 className="text-xl font-semibold text-gray-800">スケジュール入力</h2>
        <button
          onClick={handleExampleClick}
          disabled={disabled || isValidating}
          className="text-sm text-blue-600 hover:text-blue-800 disabled:text-gray-400"
        >
          サンプルを使用
        </button>
      </div>

      <textarea
        value={value}
        onChange={(e) => onChange(e.target.value)}
        disabled={disabled || isValidating}
        placeholder="スケジュールテキストをここに貼り付けてください...&#10;&#10;例:&#10;9:00-10:00 会議&#10;10:00-12:00 タスクA&#10;12:00-13:00 昼休み"
        className="w-full h-64 p-4 border border-gray-300 rounded-lg focus:ring-2 focus:ring-blue-500 focus:border-transparent resize-none font-mono text-sm disabled:bg-gray-50 disabled:text-gray-500"
      />

      <div className="mt-4 flex justify-between items-center">
        <div className="text-sm text-gray-600">
          {value.length > 0 ? `${value.length} 文字` : ''}
        </div>
        <button
          onClick={onValidate}
          disabled={!value.trim() || isValidating || disabled}
          className="px-6 py-2 bg-blue-600 text-white rounded-lg hover:bg-blue-700 disabled:bg-gray-300 disabled:cursor-not-allowed transition-colors font-medium"
        >
          {isValidating ? '検証中...' : '検証開始'}
        </button>
      </div>
    </div>
  );
}
