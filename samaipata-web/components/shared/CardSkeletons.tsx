import { Skeleton } from "@/components/ui/skeleton";
import { Card, CardContent } from "@/components/ui/card";

export function AtractivoSkeleton() {
  return (
    <Card className="overflow-hidden border-none bg-stone-50/50 backdrop-blur-sm shadow-sm">
      {/* Contenedor de Imagen */}
      <Skeleton className="h-64 w-full rounded-none" />
      
      {/* Contenido */}
      <CardContent className="p-5 space-y-4">
        <Skeleton className="h-7 w-3/4" />
        <div className="space-y-2">
          <Skeleton className="h-4 w-full" />
          <Skeleton className="h-4 w-5/6" />
        </div>
        
        <div className="pt-4 flex gap-4 border-t border-stone-100">
          <Skeleton className="h-4 w-20" />
          <Skeleton className="h-4 w-16" />
        </div>
      </CardContent>
    </Card>
  );
}

export function ServicioSkeleton() {
  return (
    <Card className="overflow-hidden border-none bg-stone-50/50 backdrop-blur-sm shadow-sm">
      <Skeleton className="h-56 w-full rounded-none" />
      <CardContent className="p-5 space-y-4">
        <div className="flex justify-between items-start">
          <Skeleton className="h-7 w-1/2" />
        </div>
        <div className="space-y-2">
          <Skeleton className="h-4 w-full" />
          <Skeleton className="h-4 w-2/3" />
        </div>
        <div className="pt-4 space-y-3 border-t border-stone-100">
          <Skeleton className="h-4 w-1/2" />
          <Skeleton className="h-4 w-1/3" />
          <Skeleton className="h-10 w-full rounded-lg" />
        </div>
      </CardContent>
    </Card>
  );
}
