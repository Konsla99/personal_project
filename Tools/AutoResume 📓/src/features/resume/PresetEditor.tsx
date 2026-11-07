import { useState } from 'react';
import type { ProfilePreset } from '../profile/model';

interface PresetEditorProps {
  presets: ProfilePreset[];
  activePreset: ProfilePreset;
  onSelect: (presetId: string) => void;
  onRename: (name: string) => void;
  onDuplicate: (name: string) => void;
  onDelete: () => void;
}

export default function PresetEditor({ presets, activePreset, onSelect, onRename, onDuplicate, onDelete }: PresetEditorProps) {
  const [newName, setNewName] = useState('새 선택안');
  return (
    <section className="preset-panel">
      <div className="preset-select-block">
        <label>
          <span>프로필 선택안</span>
          <select aria-label="프로필 선택안" value={activePreset.id} onChange={(event) => onSelect(event.target.value)}>
            {presets.map((preset) => <option key={preset.id} value={preset.id}>{preset.name}</option>)}
          </select>
        </label>
        <label>
          <span>선택안 이름</span>
          <input aria-label="선택안 이름" value={activePreset.name} onChange={(event) => onRename(event.target.value)} />
        </label>
      </div>
      <div className="preset-actions">
        <label>
          <span>새 선택안 이름</span>
          <input aria-label="새 선택안 이름" value={newName} onChange={(event) => setNewName(event.target.value)} />
        </label>
        <button className="button button-primary" type="button" onClick={() => onDuplicate(newName.trim())} disabled={!newName.trim()}>
          현재 선택안 복제
        </button>
        <button className="button button-quiet" type="button" onClick={onDelete} disabled={presets.length < 2}>
          선택안 삭제
        </button>
      </div>
      <p className="hint">복제하면 현재 선택안이 참조하는 섹션 대안도 함께 복사되어 새 선택안을 따로 수정할 수 있습니다.</p>
    </section>
  );
}
