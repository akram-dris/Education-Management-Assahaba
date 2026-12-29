import { useQuery } from '@tanstack/react-query';
import { useState } from 'react';
import { Link, useNavigate } from 'react-router';
import { api, type News as NewsItem } from '../api';
import { Icon } from '../components/Icon';
import { ConfirmDialog, FileImage, IconButton, Loaded, PageHeader } from '../components/ui';
import { date } from '../format';
import { t } from '../settings';

export function News() {
  const news = useQuery({ queryKey: ['news'], queryFn: api.news });
  const navigate = useNavigate();
  const [deleted, setDeleted] = useState<NewsItem>();
  return (
    <>
      <PageHeader title={t('News')} text={t('Students, teachers and parents see these on their Home')}>
        <Link to="/news/new" className="button"><Icon name="add" size={18} />{t('Post news')}</Link>
      </PageHeader>
      <Loaded queries={[news]}>
        {() => (
          <>
            {news.data!.length === 0 && <p className="subtitle">{t('There is no news yet.')}</p>}
            <div className="news-grid">
              {news.data!.map((item) => (
                <article key={item.id} className="news-card">
                  {item.imageId && <FileImage id={item.imageId} alt="" className="photo" />}
                  <div>
                    <span className="small">{date(item.createdAt)}</span>
                    <h2>{item.title}</h2>
                    <p>{item.content}</p>
                    <div className="icon-buttons start">
                      <IconButton icon="edit" green label={t('Edit {name}', { name: item.title })} onClick={() => navigate(`/news/${item.id}`)} />
                      <IconButton icon="trash" label={t('Delete {name}', { name: item.title })} onClick={() => setDeleted(item)} />
                    </div>
                  </div>
                </article>
              ))}
            </div>
          </>
        )}
      </Loaded>
      {deleted && (
        <ConfirmDialog
          title={t('Delete this news?')}
          text={t('“{title}” will disappear from the app. You cannot undo this.', { title: deleted.title })}
          keep={t('Keep news')}
          action={t('Delete news')}
          onConfirm={() => api.deleteNews(deleted.id)}
          onClose={() => setDeleted(undefined)}
        />
      )}
    </>
  );
}
