ARG TARGETARCH
FROM public.ecr.aws/amazonlinux/amazonlinux:2023-minimal@sha256:75a2d4226d9b98c914d7eed878a03bef4f365ad548be5d28d464ccba504cec79 AS package-amd64
ADD --checksum=sha256:4be0b40c68e402c3a5e107099fa8ff6344f5cf78d8871eaff48bcf931e4e0d63 https://downloads.aws.com/aws-emulator/packages/aws-emulator/LTS/aws-emulator-1.0.583-1-x86_64.rpm /tmp/aws-emulator.rpm

FROM public.ecr.aws/amazonlinux/amazonlinux:2023-minimal@sha256:75a2d4226d9b98c914d7eed878a03bef4f365ad548be5d28d464ccba504cec79 AS package-arm64
ADD --checksum=sha256:b30e151de3b1fa205b7980c66f25e835797ba7b92eafa0d48dbcce212586c8f6 https://downloads.aws.com/aws-emulator/packages/aws-emulator/LTS/aws-emulator-1.0.583-1-aarch64.rpm /tmp/aws-emulator.rpm

FROM package-${TARGETARCH}
RUN rpm -i /tmp/aws-emulator.rpm && rm /tmp/aws-emulator.rpm \
    && mkdir -p /home/emulator && chown 1000 /home/emulator
USER 1000
ENV HOME=/home/emulator EMULATOR_BIND_ADDRESS=0.0.0.0
ENTRYPOINT ["aws-emulator"]
