const chat = document.getElementById('chat');
const form = document.getElementById('uploadForm');
const fileInput = document.getElementById('fileInput');

function appendMessage(text, cls='system'){
  const el = document.createElement('div');
  el.className = 'message ' + cls;
  const pre = document.createElement('pre');
  pre.textContent = text;
  el.appendChild(pre);
  chat.appendChild(el);
  chat.scrollTop = chat.scrollHeight;
}

form.addEventListener('submit', async (e)=>{
  e.preventDefault();
  const file = fileInput.files[0];
  if (!file){ appendMessage('Please choose an Excel file to upload.', 'system'); return; }

  appendMessage('Uploading ' + file.name + '...', 'system');
  const fd = new FormData();
  fd.append('file', file);

  try{
    const resp = await fetch('/api/forms/load-excel', { method: 'POST', body: fd });
    if (!resp.ok){
      const txt = await resp.text();
      appendMessage('Error: ' + resp.status + ' - ' + txt, 'system');
      return;
    }
    const json = await resp.json();
    appendMessage('Upload complete. Normalized placeholders: ' + (json.Placeholders||[]).join(', '), 'system');
    appendMessage(JSON.stringify(json, null, 2), 'user');
  }catch(err){
    appendMessage('Upload failed: ' + err.message, 'system');
  }
});
