import 'package:flutter/widgets.dart';
import 'package:go_router/go_router.dart';

/// Back aman: pop jika ada stack, else ke fallback (default Bazar).
void goBackOr(BuildContext context, [String fallback = '/bazar']) {
  if (context.canPop()) {
    context.pop();
  } else {
    context.go(fallback);
  }
}
