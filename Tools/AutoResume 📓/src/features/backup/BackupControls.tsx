import { useState, type ChangeEvent } from 'react';
import { exportWorkspace, importWorkspace } from './json-backup';
import type { ResumeWorkspace } from '../profile/model';

interface BackupControlsProps {
  workspace: ResumeWorkspace | null;
  onReplace: (workspace: ResumeWorkspace) => void;
}

export default function BackupControls({ workspace, onReplace }: BackupControlsProps) {
  const [message, setMessage] = useState('');

  const download = () => {
    if (!workspace) return;
    const url = URL.createObjectURL(exportWorkspace(workspace));
    const anchor = document.createElement('a');
    anchor.href = url;
    anchor.download = `autoresume-${new Date().toISOString().slice(0, 10)}.json`;
    anchor.click();
    URL.revokeObjectURL(url);
    setMessage('JSON 백업 파일을 만들었습니다. 안전한 곳에 보관하세요.');
  };

  const restore = async (event: ChangeEvent<HTMLInputElement>) => {
    const file = event.target.files?.[0];
    event.target.value = '';
    if (!file) return;
    try {
      const imported = await importWorkspace(file);
      if (workspace && !window.confirm('현재 AutoResume 데이터를 백업 파일의 내용으로 교체할까요?')) return;
      onReplace(imported);
      setMessage('백업을 불러왔습니다. 로컬 저장을 기다리고 있습니다.');
    } catch (error) {
      setMessage(error instanceof Error ? error.message : '백업 파일을 불러오지 못했습니다.');
    }
  };

  return (
    <section className="backup-panel" id="backup">
      <div>
        <p className="eyebrow">데이터 관리</p>
        <h2>백업과 복원</h2>
        <p className="muted">이력서 원문, 선택안, 사이트별 매핑은 이 브라우저의 IndexedDB에만 저장됩니다.</p>
      </div>
      <div className="backup-actions">
        <button className="button button-secondary" type="button" onClick={download} disabled={!workspace}>JSON 백업 다운로드</button>
        <label className="button button-secondary file-button">
          JSON 백업 불러오기
          <input type="file" accept="application/json,.json" onChange={restore} />
        </label>
      </div>
      {message && <p className="status-line" role="status">{message}</p>}
    </section>
  );
}
