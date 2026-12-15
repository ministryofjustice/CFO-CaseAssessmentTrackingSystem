# Deployment Notes

This helm deployment makes use of the generic-service chart, see chart documentation here:

<https://github.com/ministryofjustice/hmpps-helm-charts/tree/main/charts/generic-service>

The general consumer autoscales in preprod (2-6 replicas, 75% CPU and memory)
and prod (2-8 replicas, 70% CPU and memory). Utilization is measured against
container resource requests, not queue depth. The payment consumer remains a
single replica with a Recreate strategy because it must not process concurrently.
