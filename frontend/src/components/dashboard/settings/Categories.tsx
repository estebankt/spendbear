'use client';

import { zodResolver } from '@hookform/resolvers/zod';
import { AnimatePresence } from 'motion/react';
import { useState } from 'react';
import { useForm } from 'react-hook-form';
import Button from '@/components/ui/Button';
import Card from '@/components/ui/Card';
import Dialog from '@/components/ui/Dialog';
import Field from '@/components/ui/Field';
import Icon from '@/components/ui/Icon';
import IconButton from '@/components/ui/IconButton';
import LoadError from '@/components/ui/LoadError';
import { SkeletonRows } from '@/components/ui/Skeleton';
import StateMessage from '@/components/ui/StateMessage';
import { categorySchema, type CategoryInput } from '@/lib/api/schemas';
import type { ApiCategory } from '@/lib/api/types';
import { CATEGORY_ICONS, categoryLook, DEFAULT_ICON, DEFAULT_TINT, TINTS } from '@/lib/category-look';
import { useCategories, useDeleteCategory, useSaveCategory } from '@/lib/hooks/use-categories';

type Open = { kind: 'form'; category?: ApiCategory } | { kind: 'delete'; category: ApiCategory } | null;

export default function Categories() {
  const query = useCategories();
  const { data: categories, isLoading } = query;
  const [open, setOpen] = useState<Open>(null);
  const own = categories?.filter((category) => !category.isSystemCategory) ?? [];

  return (
    <Card
      title="Your categories"
      description="In addition to the built-in ones"
      action={categories && { label: 'Add category', onClick: () => setOpen({ kind: 'form' }) }}
    >
      {isLoading ? (
        <SkeletonRows rows={3} label="Loading categories" />
      ) : !categories ? (
        <LoadError title="Your categories could not be loaded" query={query} />
      ) : own.length === 0 ? (
        <StateMessage kind="empty" title="No categories of your own" description="Add one when the built-in ones don't fit." />
      ) : (
        <ul className="divide-y">
          {own.map((category) => {
            const look = categoryLook(category);
            return (
              <li key={category.id} className="flex items-center gap-2.5 py-1.5 pl-card pr-2 text-sm">
                <Icon name={look.icon} style={{ color: look.color }} />
                <span className="min-w-0 flex-1 truncate font-medium text-ink">{category.name}</span>
                <IconButton icon="edit" label={`Edit ${category.name}`} onClick={() => setOpen({ kind: 'form', category })} />
                <IconButton icon="delete" label={`Delete ${category.name}`} onClick={() => setOpen({ kind: 'delete', category })} />
              </li>
            );
          })}
        </ul>
      )}
      <AnimatePresence>
        {open?.kind === 'form' && <CategoryForm category={open.category} onClose={() => setOpen(null)} />}
        {open?.kind === 'delete' && (
          <DeleteCategoryDialog
            category={open.category}
            others={categories?.filter((category) => category.id !== open.category.id) ?? []}
            onClose={() => setOpen(null)}
          />
        )}
      </AnimatePresence>
    </Card>
  );
}

const CHOICE =
  'flex h-9 cursor-pointer items-center justify-center rounded-control border border-transparent text-muted transition-colors hover:bg-sunken has-checked:border-accent has-checked:bg-sunken has-checked:text-ink has-focus-visible:outline-2 has-focus-visible:outline-accent';

function CategoryForm({ category, onClose }: { category?: ApiCategory; onClose: () => void }) {
  const save = useSaveCategory();
  const {
    register,
    handleSubmit,
    formState: { errors },
  } = useForm<CategoryInput>({
    resolver: zodResolver(categorySchema),
    defaultValues: {
      name: category?.name ?? '',
      description: category?.description,
      icon: category?.icon ?? DEFAULT_ICON,
      color: category?.color ?? DEFAULT_TINT,
    },
  });

  return (
    <Dialog title={category ? 'Edit category' : 'New category'} onClose={onClose} busy={save.isPending}>
      <form
        onSubmit={handleSubmit((input) => save.mutate({ id: category?.id, input }, { onSuccess: onClose }))}
        className="flex min-h-0 flex-col"
      >
        <div className="space-y-3 overflow-y-auto p-card">
          <Field label="Name" error={errors.name?.message}>
            <input type="text" {...register('name')} className="field" />
          </Field>
          <fieldset>
            <legend className="mb-1 text-xs font-medium text-ink">Icon</legend>
            <div className="grid grid-cols-8 gap-1">
              {CATEGORY_ICONS.map((icon) => (
                <label key={icon} className={CHOICE} title={icon.replaceAll('_', ' ')}>
                  <input type="radio" value={icon} aria-label={icon.replaceAll('_', ' ')} {...register('icon')} className="sr-only" />
                  <Icon name={icon} size={20} />
                </label>
              ))}
            </div>
          </fieldset>
          <fieldset>
            <legend className="mb-1 text-xs font-medium text-ink">Color</legend>
            <div className="grid grid-cols-8 gap-1">
              {Object.entries(TINTS).map(([name, value]) => (
                <label key={name} className={CHOICE} title={name}>
                  <input type="radio" value={name} aria-label={name} {...register('color')} className="sr-only" />
                  <span className="h-4 w-4 rounded-full" style={{ backgroundColor: value }} />
                </label>
              ))}
            </div>
          </fieldset>
        </div>
        <div className="flex justify-end gap-2 border-t px-card py-3">
          <Button variant="secondary" size="sm" onClick={onClose} disabled={save.isPending}>
            Cancel
          </Button>
          <Button type="submit" size="sm" disabled={save.isPending}>
            {save.isPending ? 'Saving...' : category ? 'Save changes' : 'Add category'}
          </Button>
        </div>
      </form>
    </Dialog>
  );
}

interface DeleteCategoryDialogProps {
  category: ApiCategory;
  others: ApiCategory[];
  onClose: () => void;
}

function DeleteCategoryDialog({ category, others, onClose }: DeleteCategoryDialogProps) {
  const [moveTo, setMoveTo] = useState('');
  const remove = useDeleteCategory();

  return (
    <Dialog title={`Delete "${category.name}"?`} onClose={onClose} busy={remove.isPending}>
      <form
        onSubmit={(event) => {
          event.preventDefault();
          if (moveTo) remove.mutate({ id: category.id, moveTo }, { onSuccess: onClose });
        }}
      >
        <div className="space-y-3 p-card">
          <p className="text-sm text-muted">Its transactions and budgets move to another category. This cannot be undone.</p>
          <Field label="Move them to">
            <select value={moveTo} onChange={(event) => setMoveTo(event.target.value)} className="field">
              <option value="">Select a category</option>
              {others.map((other) => (
                <option key={other.id} value={other.id}>{other.name}</option>
              ))}
            </select>
          </Field>
        </div>
        <div className="flex justify-end gap-2 border-t px-card py-3">
          <Button variant="secondary" size="sm" onClick={onClose} disabled={remove.isPending}>
            Cancel
          </Button>
          <Button type="submit" variant="danger" size="sm" disabled={!moveTo || remove.isPending}>
            {remove.isPending ? 'Deleting...' : 'Move and delete'}
          </Button>
        </div>
      </form>
    </Dialog>
  );
}
