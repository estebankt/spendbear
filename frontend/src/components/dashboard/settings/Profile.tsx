'use client';

import { zodResolver } from '@hookform/resolvers/zod';
import { useForm } from 'react-hook-form';
import Button from '@/components/ui/Button';
import Card from '@/components/ui/Card';
import Field from '@/components/ui/Field';
import LoadError from '@/components/ui/LoadError';
import { SkeletonRows } from '@/components/ui/Skeleton';
import { updateProfileSchema, type UpdateProfileInput } from '@/lib/api/schemas';
import type { ApiUser } from '@/lib/api/types';
import { useCurrentUser, useUpdateProfile } from '@/lib/hooks/use-identity';

export default function Profile() {
  const query = useCurrentUser();
  const { data: user, isLoading } = query;

  return (
    <Card title="Profile">
      {isLoading ? (
        <SkeletonRows rows={3} label="Loading profile" />
      ) : user ? (
        <ProfileForm user={user} />
      ) : (
        <LoadError title="Your profile could not be loaded" query={query} />
      )}
    </Card>
  );
}

function ProfileForm({ user }: { user: ApiUser }) {
  const updateProfile = useUpdateProfile();
  const {
    register,
    handleSubmit,
    formState: { errors },
  } = useForm<UpdateProfileInput>({
    resolver: zodResolver(updateProfileSchema),
    defaultValues: { firstName: user.firstName, lastName: user.lastName },
  });

  return (
    <form onSubmit={handleSubmit((input) => updateProfile.mutate(input))} className="space-y-3 p-card">
      <div className="grid gap-3 sm:grid-cols-2">
        <Field label="First name" error={errors.firstName?.message}>
          <input type="text" autoComplete="given-name" {...register('firstName')} className="field" />
        </Field>
        <Field label="Last name" hint="(optional)" error={errors.lastName?.message}>
          <input type="text" autoComplete="family-name" {...register('lastName')} className="field" />
        </Field>
      </div>
      <div className="flex flex-wrap items-end justify-between gap-3">
        <div className="min-w-0 text-sm">
          <p className="text-xs font-medium text-ink">Email</p>
          <p className="break-all text-muted">{user.email}</p>
        </div>
        <Button type="submit" size="sm" disabled={updateProfile.isPending}>
          {updateProfile.isPending ? 'Saving...' : 'Save name'}
        </Button>
      </div>
    </form>
  );
}
