import { useMutation, useQuery } from '@tanstack/react-query';
import { useRef, useState } from 'react';
import { Link, useNavigate, useParams } from 'react-router';
import { api, type News } from '../api';
import logo from '../assets/logo.svg';
import { Icon } from '../components/Icon';
import { ErrorText, FileImage, Loaded, PageHeader, submit, TextArea, TextField, useChange } from '../components/ui';
import { t } from '../settings';

const maxPhotoSize = 10 * 1024 * 1024;

export function NewsForm() {
  const { id } = useParams();
  const news = useQuery({ queryKey: ['news'], queryFn: api.news, enabled: id !== undefined });
  if (!id) return <Editor />;
  const item = news.data?.find((other) => other.id === id);
  if (item) return <Editor key={item.id} item={item} />;
  return (
    <>
      <PageHeader title={news.data ? t('News not found') : t('Edit news')} back={{ to: '/news', label: t('News') }} />
      <Loaded queries={[news]}>{() => <p className="subtitle">{t('It may have been deleted.')}</p>}</Loaded>
    </>
  );
}

function Editor({ item }: { item?: News }) {
  const navigate = useNavigate();
  const [title, setTitle] = useState(item?.title ?? '');
  const [content, setContent] = useState(item?.content ?? '');
  const [imageId, setImageId] = useState(item?.imageId ?? null);
  const [isDragging, setIsDragging] = useState(false);
  const fileInput = useRef<HTMLInputElement>(null);

  const upload = useMutation({
    mutationFn: async (file: File) => {
      if (!['image/jpeg', 'image/png'].includes(file.type)) throw new Error(t('Choose a JPG or PNG photo.'));
      if (file.size > maxPhotoSize) throw new Error(t('The photo is larger than 10 MB. Choose a smaller one.'));
      return api.uploadFile(file);
    },
    onSuccess: setImageId,
  });
  const save = useChange(
    async () => {
      const news = { title: title.trim(), content: content.trim(), imageId };
      await (item ? api.updateNews(item.id, news) : api.addNews(news));
    },
    () => navigate('/news'),
  );
  const paragraphs = content.split(/\n\s*\n/).map((text) => text.trim()).filter(Boolean);

  return (
    <form className="form-page" onSubmit={submit(() => save.mutate())}>
      <PageHeader title={item ? t('Edit news') : t('Post news')} text={t('Everyone in the school will see it')} back={{ to: '/news', label: t('News') }}>
        <Link to="/news" className="button grey">{t('Cancel')}</Link>
        <button className="button" disabled={save.isPending || upload.isPending}>{item ? t('Save changes') : t('Post')}</button>
      </PageHeader>
      <ErrorText error={save.error} />
      <div className="news-form">
        <div className="news-fields">
          <TextField label={t('Title')} required maxLength={200} value={title} onChange={(e) => setTitle(e.target.value)} />
          <TextArea label={t('Text')} required maxLength={20000} rows={9} value={content} onChange={(e) => setContent(e.target.value)} />
          <div className="field">
            <span className="label">{t('Photo')}</span>
            <button
              type="button"
              className={`drop${isDragging ? ' dragging' : ''}`}
              disabled={upload.isPending}
              onClick={() => fileInput.current!.click()}
              onDragOver={(event) => { event.preventDefault(); setIsDragging(true); }}
              onDragLeave={() => setIsDragging(false)}
              onDrop={(event) => {
                event.preventDefault();
                setIsDragging(false);
                const file = event.dataTransfer.files[0];
                if (file) upload.mutate(file);
              }}
            >
              <Icon name="image" size={28} />
              {upload.isPending ? <span>{t('Uploading…')}</span> : (
                <span>
                  {imageId ? t('Drop another photo here, or') : t('Drop a photo here, or')}{' '}
                  <span className="green-text">{t('choose a file')}</span>
                </span>
              )}
            </button>
            <input
              ref={fileInput} type="file" accept="image/jpeg,image/png" hidden aria-label={t('Photo')}
              onChange={(event) => {
                const file = event.target.files?.[0];
                if (file) upload.mutate(file);
                // The same file can be chosen again.
                event.target.value = '';
              }}
            />
            <ErrorText error={upload.error} />
            {imageId && (
              <div><button type="button" className="button grey" onClick={() => setImageId(null)}>{t('Remove photo')}</button></div>
            )}
          </div>
        </div>
        <div className="preview">
          <span className="label">{t('How it looks in the app')}</span>
          <div className="phone">
            <div className="phone-brand"><img src={logo} alt="" /><span>{t('THE COMPANIONS SCHOOL')}</span></div>
            {imageId && <FileImage id={imageId} alt="" className="phone-photo" />}
            <strong>{title || t('Title')}</strong>
            {paragraphs.length > 0
              ? paragraphs.map((text, index) => <p key={index} className="text">{text}</p>)
              : <p className="text">{t('Your text')}</p>}
          </div>
        </div>
      </div>
    </form>
  );
}
