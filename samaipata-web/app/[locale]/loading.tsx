import { Skeleton } from "@/components/ui/skeleton"
import { Card, CardContent, CardHeader } from "@/components/ui/card"

function AtractivoCardSkeleton() {
  return (
    <Card className="overflow-hidden border border-border bg-card">
      {/* Image skeleton */}
      <div className="relative h-56 w-full bg-muted">
        <Skeleton className="absolute inset-0 rounded-none" />
        {/* Badge skeletons */}
        <div className="absolute top-4 left-4 flex gap-2">
          <Skeleton className="h-6 w-20 rounded-full" />
        </div>
        <div className="absolute bottom-4 right-4">
          <Skeleton className="h-6 w-16 rounded-full" />
        </div>
      </div>

      <CardHeader className="pb-2">
        <Skeleton className="h-6 w-3/4" />
      </CardHeader>

      <CardContent className="space-y-4">
        {/* Description lines */}
        <div className="space-y-2">
          <Skeleton className="h-4 w-full" />
          <Skeleton className="h-4 w-5/6" />
        </div>

        {/* Metadata row */}
        <div className="flex items-center gap-4 pt-4 border-t border-border">
          <Skeleton className="h-4 w-20" />
          <Skeleton className="h-4 w-24" />
        </div>
      </CardContent>
    </Card>
  )
}

function HeroSkeleton() {
  return (
    <section className="bg-muted border-b py-16 lg:py-24">
      <div className="container mx-auto px-4 max-w-7xl">
        <div className="max-w-3xl space-y-4">
          <Skeleton className="h-12 md:h-16 w-3/4" />
          <div className="space-y-2">
            <Skeleton className="h-6 md:h-8 w-full" />
            <Skeleton className="h-6 md:h-8 w-5/6" />
          </div>
        </div>
      </div>
    </section>
  )
}

function StatsBarSkeleton() {
  return (
    <div className="bg-card border-b">
      <div className="container mx-auto px-4 max-w-7xl py-4">
        <div className="flex items-center gap-6">
          <Skeleton className="h-4 w-40" />
          <Skeleton className="h-4 w-48" />
        </div>
      </div>
    </div>
  )
}

export default function AtractivosLoading() {
  return (
    <div className="min-h-screen bg-background">
      {/* Hero Section Skeleton */}
      <HeroSkeleton />

      {/* Stats Bar Skeleton */}
      <StatsBarSkeleton />

      {/* Cards Grid Skeleton */}
      <section className="container mx-auto px-4 max-w-7xl py-12 lg:py-16">
        <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-6 lg:gap-8">
          {Array.from({ length: 6 }).map((_, i) => (
            <AtractivoCardSkeleton key={i} />
          ))}
        </div>
      </section>
    </div>
  )
}
