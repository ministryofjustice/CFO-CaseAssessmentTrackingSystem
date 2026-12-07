#!/usr/bin/env bash
set -euo pipefail

local_aws="$(cd "$(dirname "$0")" && pwd)/aws-local.sh"
suffix="$(python3 -c 'import uuid; print(uuid.uuid4().hex)')"
topic=""
queue=""

cleanup() {
    local status=$?
    if [[ -n "$queue" ]]; then
        bash "$local_aws" sqs delete-queue --queue-url "$queue" >/dev/null || {
            echo "Failed to delete smoke-test queue: $queue" >&2
            status=1
        }
    fi
    if [[ -n "$topic" ]]; then
        bash "$local_aws" sns delete-topic --topic-arn "$topic" >/dev/null || {
            echo "Failed to delete smoke-test topic: $topic" >&2
            status=1
        }
    fi
    exit "$status"
}
trap cleanup EXIT

topic="$(bash "$local_aws" sns create-topic --name "cats-smoke-$suffix" --query TopicArn --output text)"
queue="$(bash "$local_aws" sqs create-queue --queue-name "cats-smoke-$suffix" --query QueueUrl --output text)"
queue_arn="$(bash "$local_aws" sqs get-queue-attributes --queue-url "$queue" --attribute-names QueueArn --query Attributes.QueueArn --output text)"
attributes="$(python3 -c '
import json, sys
queue_arn, topic_arn = sys.argv[1:]
policy = {"Version": "2012-10-17", "Statement": [{"Effect": "Allow", "Principal": {"Service": "sns.amazonaws.com"}, "Action": "sqs:SendMessage", "Resource": queue_arn, "Condition": {"ArnEquals": {"aws:SourceArn": topic_arn}}}]}
print(json.dumps({"Policy": json.dumps(policy)}))
' "$queue_arn" "$topic")"
bash "$local_aws" sqs set-queue-attributes --queue-url "$queue" --attributes "$attributes"
bash "$local_aws" sns subscribe --topic-arn "$topic" --protocol sqs --notification-endpoint "$queue_arn" \
    --attributes '{"RawMessageDelivery":"true","FilterPolicy":"{\"eventName\":[\"cats-smoke\"]}"}' >/dev/null

bash "$local_aws" sns publish --topic-arn "$topic" --message "ignored" \
    --message-attributes '{"eventName":{"DataType":"String","StringValue":"other"}}' >/dev/null
bash "$local_aws" sns publish --topic-arn "$topic" --message "cats-emulator-smoke-test" \
    --message-attributes '{"eventName":{"DataType":"String","StringValue":"cats-smoke"}}' >/dev/null

messages="$(bash "$local_aws" sqs receive-message --queue-url "$queue" --wait-time-seconds 5 --max-number-of-messages 10 --output json)"
python3 -c '
import json, sys
messages = json.load(sys.stdin).get("Messages", [])
if len(messages) != 1 or messages[0]["Body"] != "cats-emulator-smoke-test":
    raise SystemExit("SNS/SQS smoke test failed: unexpected messages")
print("SNS/SQS filtered delivery passed.")
' <<< "$messages"
